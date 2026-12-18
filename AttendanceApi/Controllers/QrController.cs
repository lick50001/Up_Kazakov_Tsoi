using AttendanceApi.Data;
using AttendanceApi.DTOs;
using AttendanceApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Controllers;

/// <summary>
/// Сканирование QR-кодов студентами, цикличная выборочная проверка и ручная генерация QR.
/// </summary>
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
            return StatusCode(403, "Этот QR-код предназначен для другого студента");

        var device = await _db.StudentDevices.FindAsync(req.IdStudent);
        if (device == null || device.DeviceId != req.DeviceId)
            return StatusCode(403, "Неверное устройство (DeviceId не совпадает)");

        var record = await _db.AttendanceRecords
            .FirstOrDefaultAsync(r => r.IdLesson == qr.IdLesson && r.IdStudent == req.IdStudent);
        if (record == null)
            return StatusCode(403, "Вы не числитесь на этой паре");

        var now = DateTime.Now;
        record.Status = "Present";

        if (record.CheckInTime == null)
            record.CheckInTime = now;

        record.LastUpdated = now;

        if (qr.TokenType == "ManualRecovery")
            record.IsRecovered = true;

        if (qr.TokenType != "Initial")
            qr.IsUsed = true;

        await _db.SaveChangesAsync();
        return Ok(new
        {
            Message = "Отметка принята",
            record.IdLesson,
            record.Status,
            record.CheckInTime,
            record.LastUpdated,
            record.IsRecovered
        });
    }

    /// <summary>
    /// Генерирует QR на 30 секунд: для конкретного студента (idStudent) или случайного
    /// ещё не проверенного присутствующего студента (с учётом excludeIds).
    /// Если все присутствующие уже проверены — возвращает 204 NoContent.
    /// </summary>
    [HttpPost("random-check/{idLesson:int}")]
    public async Task<IActionResult> CreateRandomCheck(
        int idLesson,
        [FromQuery] int? idStudent = null,
        [FromQuery] string? excludeIds = null)
    {
        int targetStudentId;

        if (idStudent.HasValue)
        {
            var existsOnLesson = await _db.AttendanceRecords
                .AnyAsync(r => r.IdLesson == idLesson && r.IdStudent == idStudent.Value);

            if (!existsOnLesson)
                return BadRequest("Сначала запустите пару для группы (студент не числится на этой паре)");

            targetStudentId = idStudent.Value;
        }
        else
        {
            var excluded = new HashSet<int>();
            if (!string.IsNullOrWhiteSpace(excludeIds))
            {
                foreach (var part in excludeIds.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (int.TryParse(part.Trim(), out var parsedId))
                        excluded.Add(parsedId);
                }
            }

            var presentStudents = await _db.AttendanceRecords
                .Where(r => r.IdLesson == idLesson && r.Status == "Present")
                .Select(r => r.IdStudent)
                .ToListAsync();

            var candidates = presentStudents.Where(id => !excluded.Contains(id)).ToList();

            if (candidates.Count == 0)
                return NoContent();


            targetStudentId = candidates[Random.Shared.Next(candidates.Count)];
        }

        var qr = new QrToken
        {
            IdLesson = idLesson,
            IdTargetStudent = targetStudentId,
            Token = Guid.NewGuid().ToString("N"),
            TokenType = idStudent.HasValue ? "ManualRecovery" : "RandomCheck",
            CreatedAt = DateTime.Now,
            ExpiresAt = DateTime.Now.AddSeconds(30)
        };

        _db.QrTokens.Add(qr);
        await _db.SaveChangesAsync();

        return Ok(new { qr.IdLesson, qr.IdTargetStudent, qr.Token, qr.ExpiresAt });
    }

    /// <summary>
    /// Завершает 30-секундную проверку: если студент не успел отсканировать код,
    /// переводит его статус в Absent.
    /// </summary>
    [HttpPost("finish-check/{token}")]
    public async Task<IActionResult> FinishCheck(string token)
    {
        var qr = await _db.QrTokens.FirstOrDefaultAsync(t => t.Token == token);
        if (qr == null) return NotFound();

        if (qr.TokenType == "RandomCheck" && !qr.IsUsed && qr.IdTargetStudent.HasValue)
        {
            qr.IsUsed = true;

            var record = await _db.AttendanceRecords
                .FirstOrDefaultAsync(r => r.IdLesson == qr.IdLesson && r.IdStudent == qr.IdTargetStudent.Value);

            if (record != null)
            {
                record.Status = "Absent";
                record.LastUpdated = DateTime.Now;
            }

            await _db.SaveChangesAsync();
            return Ok(new { MarkedAbsent = true, IdStudent = qr.IdTargetStudent.Value });
        }

        return Ok(new { MarkedAbsent = false });
    }

    /// <summary>
    /// Проверяет, есть ли сейчас активный проверочный QR-код для данного студента (для пуш-уведомления).
    /// </summary>
    [HttpGet("pending-check/{idStudent:int}")]
    public async Task<IActionResult> GetPendingCheck(int idStudent)
    {
        var now = DateTime.Now;
        var activeQr = await _db.QrTokens
            .Where(t => t.IdTargetStudent == idStudent
                        && (t.TokenType == "RandomCheck" || t.TokenType == "ManualRecovery")
                        && !t.IsUsed
                        && t.ExpiresAt > now)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync();

        if (activeQr == null)
            return Ok(new { HasCheck = false });

        int secondsLeft = Math.Max(1, (int)(activeQr.ExpiresAt - now).TotalSeconds);
        return Ok(new
        {
            HasCheck = true,
            activeQr.Token,
            activeQr.IdLesson,
            SecondsLeft = secondsLeft
        });
    }
}