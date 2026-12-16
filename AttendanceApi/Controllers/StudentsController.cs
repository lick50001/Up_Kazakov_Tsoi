using AttendanceApi.Data;
using AttendanceApi.DTOs;
using AttendanceApi.Models;
using AttendanceApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Controllers;

/// <summary>
/// Получение данных о студентах из внешнего сервиса и управление их устройствами в AttendanceDB.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class StudentsController : ControllerBase
{
    private readonly AttendanceDbContext _db;
    private readonly AdmissionsService _admissions;

    public StudentsController(AttendanceDbContext db, AdmissionsService admissions)
    {
        _db = db;
        _admissions = admissions;
    }

    /// <summary>
    /// Возвращает список всех зачисленных студентов из внешнего сервиса приёмной комиссии.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<ExternalStudentDto>>> GetAll()
    {
        var students = await _admissions.GetAllStudentsAsync();
        return Ok(students);
    }

    /// <summary>
    /// Возвращает информацию об учебной группе студента по его ID.
    /// </summary>
    [HttpGet("{id:int}/group")]
    public async Task<ActionResult<StudentGroupDto>>GetGroup(int id)
    {
        var group = await _admissions.GetStudentGroupAsync(id);
        if (group == null)
            return NotFound($"Группа для студента с ID {id} не найдена");

        return Ok(group);
    }

    /// <summary>
    /// Создаёт запись студента в локальной БД AttendanceDB и при необходимости привязывает DeviceId.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateOrUpdateStudent([FromBody] UpsertStudentDeviceRequest req)
    {
        var cleanDeviceId = string.IsNullOrWhiteSpace(req.DeviceId) ? null : req.DeviceId.Trim();

        if (cleanDeviceId != null)
        {
            var deviceInUse = await _db.StudentDevices
                .AnyAsync(s => s.DeviceId == cleanDeviceId && s.IdStudent != req.IdStudent);
            if (deviceInUse)
                return Conflict("Этот DeviceId уже привязан к другому студенту");
        }

        var entity = await _db.StudentDevices.FindAsync(req.IdStudent);
        if (entity == null)
        {
            entity = new StudentDevice
            {
                IdStudent = req.IdStudent,
                DeviceId = cleanDeviceId
            };
            _db.StudentDevices.Add(entity);
        }
        else if (cleanDeviceId != null)
        {
            entity.DeviceId = cleanDeviceId;
        }

        await _db.SaveChangesAsync();
        return Ok(new { entity.IdStudent, entity.DeviceId });
    }

    /// <summary>
    /// Синхронизирует список ID студентов в таблицу StudentDevices (добавляет отсутствующих с DeviceId = null).
    /// </summary>
    [HttpPost("sync")]
    public async Task<IActionResult> SyncStudents([FromBody] List<int> studentIds)
    {
        var distinctIds = studentIds.Distinct().ToList();
        var existingIds = await _db.StudentDevices
            .Where(s => distinctIds.Contains(s.IdStudent))
            .Select(s => s.IdStudent)
            .ToListAsync();

        var toAdd = distinctIds
            .Except(existingIds)
            .Select(id => new StudentDevice { IdStudent = id, DeviceId = null })
            .ToList();

        if (toAdd.Count > 0)
        {
            _db.StudentDevices.AddRange(toAdd);
            await _db.SaveChangesAsync();
        }

        return Ok(new { Added = toAdd.Count, Total = distinctIds.Count });
    }
}