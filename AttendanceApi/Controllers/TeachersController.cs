using AttendanceApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TeachersController : ControllerBase
{
    private readonly TeachersService _teachersService;

    public TeachersController(TeachersService teachersService)
    {
        _teachersService = teachersService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool onlyTeachers = false)
    {
        try
        {
            var teachers = await _teachersService.GetActiveTeachersAsync(onlyTeachers);
            return Ok(teachers);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, "Сервис найма преподавателей недоступен");
        }
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        try
        {
            var teacher = await _teachersService.GetTeacherByIdAsync(id);
            if (teacher == null)


                return NotFound("Преподаватель не найден");

            return Ok(teacher);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, "Сервис найма преподавателей недоступен");
        }
    }
}

