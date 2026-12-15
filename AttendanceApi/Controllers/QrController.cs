using AttendanceApi.Data;
using AttendanceApi.DTOs;
using AttendanceApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Controllers;

/// <summary>
/// Сканирование QR-кодов студентами и генерация выборочных проверок присутствия.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class QrController : ControllerBase
{
    private readonly AttendanceDbContext _db;

    public QrController(AttendanceDbContext db) => _db = db;

    /// <summary>
    /// Принимает отсканированный студентом QR-токен, проверяет срок действия, DeviceId и отмечает присутствие.
    /// </summary>
    /// <param name="req">Токен из QR-кода, ID студента и DeviceId устройства.</param>
    /// <response code="200">Отметка принята, статус обновлён на Present.</response>
    /// <response code="400">Срок действия QR-кода истёк или одноразовый код уже использован.</response>
    /// <response code="403">Чужой QR-код, неверный DeviceId или студент не числится на паре.</response>
    /// <response code="404">QR-код не найден.</response>
    [HttpPost("scan")]
    public async Task<IActionResult> Scan(ScanQrRequest req)
    {
        var qr = await _db.QrTokens.FirstOrDefaultAsync(t => t.Token == req.Token);
        if (qr == null) return NotFound("QR-код не найден");
        if (qr.ExpiresAt < DateTime.Now) return BadRequest("Срок действия QR-кода истёк");
        if (qr.TokenType != "Initial" && qr.IsUsed) return BadRequest("QR-код уже использован");
        if (qr.IdTargetStudent.HasValue && qr.IdTargetStudent != req.IdStudent)
            return StatusCode(403, "Этот QR-код предназначен для другого студента");

        var device = await _db.StudentDevices.FindAsync(req.IdStudent);
        if (device == null || device.DeviceId != req.DeviceId)
            return StatusCode(403, "Неверное устройство (DeviceId не совпадает)");

        var record = await _db.AttendanceRecords
            .FirstOrDefaultAsync(r => r.IdLesson == qr.IdLesson && r.IdStudent == req.IdStudent);
        if (record == null)
            return StatusCode(403, "Вы не числитесь на этой паре");

        record.Status = "Present";
        record.CheckInTime ??= DateTime.Now;
        record.LastUpdated = DateTime.Now;

        if (qr.TokenType == "ManualRecovery") record.IsRecovered = true;
        if (qr.TokenType != "Initial") qr.IsUsed = true;

        await _db.SaveChangesAsync();
        return Ok(new { Message = "Отметка принята", record.Status, record.CheckInTime });
    }

    /// <summary>
    /// Выбирает случайного присутствующего студента на паре и создаёт для него персональный QR-код на 30 секунд.
    /// </summary>
    /// <param name="idLesson">ID пары.</param>
    /// <response code="200">Персональный QR-токен сгенерирован.</response>
    /// <response code="400">На паре нет ни одного присутствующего студента.</response>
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