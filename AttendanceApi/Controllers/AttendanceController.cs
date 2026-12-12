using AttendanceApi.Data;
using AttendanceApi.DTOs;
using AttendanceApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttendanceController : ControllerBase
{
    private readonly AttendanceDbContext _db;

    public AttendanceController(AttendanceDbContext db) => _db = db;

    [HttpPost("start")]
    public async Task<IActionResult> StartLesson(StartLessonRequest req)
    {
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

    [HttpGet("lesson/{idLesson:int}")]
    public async Task<IActionResult> GetLessonAttendance(int idLesson)
    {
        var records = await _db.AttendanceRecords
            .Where(r => r.IdLesson == idLesson)
            .OrderBy(r => r.IdStudent)
            .ToListAsync();

        return Ok(records);
    }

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
}