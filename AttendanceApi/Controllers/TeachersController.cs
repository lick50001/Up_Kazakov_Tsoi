using AttendanceApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AttendanceApi.Controllers;

/// <summary>
/// Получение данных о действующих преподавателях из внешнего сервиса найма.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TeachersController : ControllerBase
{
    private readonly TeachersService _teachersService;

    public TeachersController(TeachersService teachersService)
    {
        _teachersService = teachersService;
    }

    /// <summary>
    /// Возвращает список всех действующих сотрудников из сервиса найма.
    /// </summary>
    /// <param name="onlyTeachers">Если true — оставляет только сотрудников с должностью «преподаватель».</param>
    /// <response code="200">Список преподавателей.</response>
    /// <response code="503">Внешний сервис найма недоступен.</response>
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

    /// <summary>
    /// Возвращает данные одного преподавателя по его employeeId из сервиса найма.
    /// </summary>
    /// <param name="id">Идентификатор сотрудника (employeeId).</param>
    /// <response code="200">Данные преподавателя.</response>
    /// <response code="404">Преподаватель с таким ID не найден.</response>
    /// <response code="503">Внешний сервис найма недоступен.</response>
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

