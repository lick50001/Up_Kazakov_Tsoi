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
    /// <param name="req">ID пары и список ID студентов на ней.</param>
    /// <response code="200">Пара запущена, возвращён стартовый QR-токен и время его истечения.</response>
    [HttpPost("start")]
    public async Task<IActionResult> StartLesson(StartLessonRequest req)
    {
        var existingStudentIds = await _db.StudentDevices
            .Where(s => req.StudentIds.Contains(s.IdStudent))
            .Select(s => s.IdStudent)
            .ToListAsync();

        var missingStudents = req.StudentIds
            .Distinct()
            .Except(existingStudentIds)
            .Select(id => new StudentDevice { IdStudent = id, DeviceId = null })
            .ToList();

        if (missingStudents.Count > 0)
        {
            _db.StudentDevices.AddRange(missingStudents);
            await _db.SaveChangesAsync();
        }

        var existingDevices = await _db.StudentDevices
            .Where(s => req.StudentIds.Contains(s.IdStudent))
            .Select(s => s.IdStudent)
            .ToListAsync();

        foreach (var id in req.StudentIds.Except(existingDevices))
            _db.StudentDevices.Add(new StudentDevice { IdStudent = id, DeviceId = null });

        await _db.SaveChangesAsync();

        var existingRecords = await _db.AttendanceRecords
            .Where(r => r.IdLesson == req.IdLesson)
            .Select(r => r.IdStudent)
            .ToListAsync();

        foreach (var id in req.StudentIds.Except(existingRecords))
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
    /// <param name="idLesson">ID пары.</param>
    /// <response code="200">Список записей посещаемости, отсортированный по ID студента.</response>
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
    /// <param name="req">ID пары и ID студента.</param>
    /// <response code="200">Статус студента обновлён на Present.</response>
    /// <response code="404">Студент не найден в списке этой пары.</response>
    [HttpPost("recover")]
    public async Task<IActionResult> RecoverStudent(RecoverStudentRequest req)
    {
        var record = await _db.AttendanceRecords
            .FirstOrDefaultAsync(r => r.IdLesson == req.IdLesson && r.IdStudent == req.IdStudent);

        if (record == null) return NotFound("Студент не найден на этой паре");

        record.Status = "Present";
        record.IsRecovered = true;
        record.LastUpdated = DateTime.Now;

        await _db.SaveChangesAsync();
        return Ok(record);
    }

    /// <summary>
    /// Выгружает список пропусков (Status = Absent) для системы объяснительных. Возвращает только ID пары и ID студента.
    /// </summary>
    /// <param name="idLesson">Необязательный фильтр по ID пары.</param>
    /// <param name="date">Необязательный фильтр по дате (формат YYYY-MM-DD).</param>
    /// <response code="200">Список пар (IdLesson, IdStudent) с пропусками.</response>
    [HttpGet("absences")]
    public async Task<ActionResult<List<AbsenceDto>>> GetAbsences([FromQuery] int? idLesson, [FromQuery] DateTime? date)
    {
        var query = _db.AttendanceRecords.Where(r => r.Status == "Absent");

        if (idLesson.HasValue)
            query = query.Where(r => r.IdLesson == idLesson.Value);

        if (date.HasValue)
        {
            var start = date.Value.Date;
            var end = start.AddDays(1);
            query = query.Where(r => r.LastUpdated >= start && r.LastUpdated < end);
        }

        var result = await query
            .Select(r => new AbsenceDto(r.IdLesson, r.IdStudent))
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>
    /// Устанавливает статус объяснительной для студента на конкретной паре.
    /// </summary>
    /// <param name="req">Id пары, Id студента и статус null - нет объяснительной, 0 - неуважиельная причина, 1 - уважиельная причин </param>
    /// <response code="200">Статус обновлен.</response>
    /// <response code="400">Некоректное значение(допустимо только null, 0 или 1).</response>
    /// <response code="404">Запись посещаемости для студента и пары не найдена.</response>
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

        await _db.SaveChangesAsync();
        return Ok(record);
    }
}