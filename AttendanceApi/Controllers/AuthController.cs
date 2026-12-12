using AttendanceApi.Data;
using AttendanceApi.DTOs;
using AttendanceApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AttendanceDbContext _db;

    public AuthController(AttendanceDbContext db) => _db = db;

    [HttpPost("teacher/login")]
    public async Task<IActionResult> TeacherLogin(TeacherLoginRequest req)
    {
        var teacher = await _db.TeacherAuth.FindAsync(req.IdTeacher);
        if (teacher == null || teacher.Hash_password != req.Password)
            return Unauthorized("Неверный ID преподавателя или пароль");

        return Ok(new { teacher.IdTeacher, Message = "Вход выполнен" });
    }

    [HttpPost("student/bind-device")]
    public async Task<IActionResult> BindDevice(BindDeviceRequest req)
    {
        var deviceTaken = await _db.StudentDevices
            .AnyAsync(s => s.DeviceId == req.DeviceId && s.IdStudent != req.IdStudent);
        if (deviceTaken)
            return Conflict("Это устройство уже привязано к другому студенту");

        var student = await _db.StudentDevices.FindAsync(req.IdStudent);
        if (student == null)
        {
            student = new StudentDevice { IdStudent = req.IdStudent, DeviceId = req.DeviceId };
            _db.StudentDevices.Add(student);
        }
        else if (string.IsNullOrEmpty(student.DeviceId))
        {
            student.DeviceId = req.DeviceId;
        }
        else if (student.DeviceId != req.DeviceId)
        {
            return Forbid("У студента уже привязано другое устройство");
        }

        await _db.SaveChangesAsync();
        return Ok(student);
    }
}