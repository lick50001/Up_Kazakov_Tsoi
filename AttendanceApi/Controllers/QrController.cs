using AttendanceApi.Data;
using AttendanceApi.DTOs;
using AttendanceApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QrController : ControllerBase
{
    private readonly AttendanceDbContext _db;

    public QrController(AttendanceDbContext db) => _db = db;

    [HttpPost("scan")]
    public async Task<IActionResult> Scan(ScanQrRequest req)
    {
        var qr = await _db.QrTokens.FirstOrDefaultAsync(t => t.Token == req.Token);
        if (qr == null) return NotFound("QR-код не найден");
        if (qr.ExpiresAt < DateTime.Now) return BadRequest("Срок действия QR-кода истёк");
        if (qr.TokenType != "Initial" && qr.IsUsed) return BadRequest("QR-код уже использован");
        if (qr.IdTargetStudent.HasValue && qr.IdTargetStudent != req.IdStudent)
            return Forbid("Этот QR-код предназначен для другого студента");

        var device = await _db.StudentDevices.FindAsync(req.IdStudent);
        if (device == null || device.DeviceId != req.DeviceId)
            return Forbid("Неверное устройство (DeviceId не совпадает)");

        var record = await _db.AttendanceRecords
            .FirstOrDefaultAsync(r => r.IdLesson == qr.IdLesson && r.IdStudent == req.IdStudent);
        if (record == null)
            return Forbid("Вы не числитесь на этой паре");

        record.Status = "Present";
        record.CheckInTime ??= DateTime.Now;
        record.LastUpdated = DateTime.Now;

        if (qr.TokenType == "ManualRecovery") record.IsRecovered = true;
        if (qr.TokenType != "Initial") qr.IsUsed = true;

        await _db.SaveChangesAsync();
        return Ok(new { Message = "Отметка принята", record.Status, record.CheckInTime });
    }

    [HttpPost("random-check/{idLesson:int}")]
    public async Task<IActionResult> CreateRandomCheck(int idLesson)
    {
        var presentStudents = await _db.AttendanceRecords
            .Where(r => r.IdLesson == idLesson && r.Status == "Present")
            .Select(r => r.IdStudent)
            .ToListAsync();

        if (presentStudents.Count == 0)
            return BadRequest("На паре нет присутствующих студентов");

        var targetStudentId = presentStudents[Random.Shared.Next(presentStudents.Count)];

        var qr = new QrToken
        {
            IdLesson = idLesson,
            IdTargetStudent = targetStudentId,
            Token = Guid.NewGuid().ToString("N"),
            TokenType = "RandomCheck",
            CreatedAt = DateTime.Now,
            ExpiresAt = DateTime.Now.AddSeconds(30)
        };

        _db.QrTokens.Add(qr);
        await _db.SaveChangesAsync();

        return Ok(new { qr.IdLesson, qr.IdTargetStudent, qr.Token, qr.ExpiresAt });
    }
}