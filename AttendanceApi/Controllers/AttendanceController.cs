using AttendanceApi.Data;
using AttendanceApi.DTOs;
using AttendanceApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Controllers;

/// <summary>
/// Управление парами, журналом посещаемости, ручным восстановлением и выгрузкой пропусков.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AttendanceController : ControllerBase
{
    private readonly AttendanceDbContext _db;

    public AttendanceController(AttendanceDbContext db) => _db = db;

    /// <summary>
    /// Запускает пару: создаёт записи со статусом Absent для всех студентов и генерирует стартовый QR-код на 10 минут.
    /// </summary>
    [HttpPost("start")]
    public async Task<IActionResult> StartLesson(StartLessonRequest req)
    {
        var distinctStudentIds = req.StudentIds.Distinct().ToList();

        var existingStudentIds = await _db.StudentDevices
            .Where(s => distinctStudentIds.Contains(s.IdStudent))
            .Select(s => s.IdStudent)
            .ToListAsync();

        var missingStudents = distinctStudentIds
            .Except(existingStudentIds)
            .Select(id => new StudentDevice { IdStudent = id, DeviceId = null })
            .ToList();

        if (missingStudents.Count > 0)
        {
            _db.StudentDevices.AddRange(missingStudents);
            await _db.SaveChangesAsync();
        }

        var existingRecords = await _db.AttendanceRecords
            .Where(r => r.IdLesson == req.IdLesson)
            .Select(r => r.IdStudent)
            .ToListAsync();

        foreach (var id in distinctStudentIds.Except(existingRecords))
        {
            _db.AttendanceRecords.Add(new AttendanceRecord
            {
                IdLesson = req.IdLesson,
                IdStudent = id,
                Status = "Absent"
            });
        }

        var token = new QrToken
        {
            IdLesson = req.IdLesson,
            Token = Guid.NewGuid().ToString("N"),
            TokenType = "Initial",
            CreatedAt = DateTime.Now,
            ExpiresAt = DateTime.Now.AddMinutes(10)
        };
        _db.QrTokens.Add(token);

        await _db.SaveChangesAsync();
        return Ok(new { req.IdLesson, token.Token, token.ExpiresAt });
    }

    /// <summary>
    /// Возвращает журнал посещаемости по конкретной паре.
    /// </summary>
    [HttpGet("lesson/{idLesson:int}")]
    public async Task<IActionResult> GetLessonAttendance(int idLesson)
    {
        var records = await _db.AttendanceRecords
            .Where(r => r.IdLesson == idLesson)
            .OrderBy(r => r.IdStudent)
            .ToListAsync();

        return Ok(records);
    }

    /// <summary>
    /// Ручная отметка студента преподавателем. Устанавливает Present и флаг IsRecovered.
    /// </summary>
    [HttpPost("recover")]
    public async Task<IActionResult> RecoverStudent(RecoverStudentRequest req)
    {
        var record = await _db.AttendanceRecords
            .FirstOrDefaultAsync(r => r.IdLesson == req.IdLesson && r.IdStudent == req.IdStudent);

        if (record == null) return NotFound("Студент не найден на этой паре");

        var now = DateTime.Now;
        record.Status = "Present";
        record.CheckInTime ??= now;
        record.IsRecovered = true;
        record.ExcuseStatus = null;
        record.LastUpdated = now;

        await _db.SaveChangesAsync();
        return Ok(record);
    }

    /// <summary>
    /// Выгружает список пропусков (Status = Absent) для системы объяснительных.
    /// </summary>
    [HttpGet("absences")]
    public async Task<ActionResult<List<AbsenceDto>>> GetAbsences([FromQuery] int? idLesson, [FromQuery] DateTime? date)
    {
        var query = _db.AttendanceRecords.Where(r => r.Status == "Absent");

        if (idLesson.HasValue)
            query = query.Where(r => r.IdLesson == idLesson.Value);

        if (date.HasValue)
        {
            var start = date.Value.Date;
            var end = start.AddDays(


1);
            query = query.Where(r => r.LastUpdated >= start && r.LastUpdated < end);
        }

        var result = await query
            .Select(r => new AbsenceDto(r.IdLesson, r.IdStudent))
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>
    /// Устанавливает статус объяснительной: null - нет объяснительной, 0 - неуважительная, 1 - уважительная.
    /// </summary>
    [HttpPatch("excuse-status")]
    public async Task<IActionResult> UpdateExcuseStatus(UpdateExcuseStatusRequest req)
    {
        if (req.ExcuseStatus is not (null or 0 or 1))
            return BadRequest("ExcuseStatus должен быть null, 0 или 1");

        var record = await _db.AttendanceRecords
            .FirstOrDefaultAsync(r => r.IdLesson == req.IdLesson && r.IdStudent == req.IdStudent);

        if (record == null)
            return NotFound("Запись посещаемости не найдена");

        record.ExcuseStatus = req.ExcuseStatus;
        record.LastUpdated = DateTime.Now;

        await _db.SaveChangesAsync();
        return Ok(record);
    }
}