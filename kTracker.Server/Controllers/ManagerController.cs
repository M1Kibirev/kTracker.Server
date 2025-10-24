using System.Linq;
using kTracker.Server.Configuration;
using kTracker.Server.Data;
using kTracker.Server.DTOs;
using kTracker.Server.Models;
using kTracker.Server.Requests;
using kTracker.Server.Responses;
using kTracker.Server.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace kTracker.Server.Controllers
{
    [Route("api/manager/employees")]
    [ApiController]
    [User(UserRole.Admin, UserRole.Manager)]
    public class ManagerController(AppDbContext db) : ControllerBase
    {
        private readonly AppDbContext _db = db;

        private const string CLASS_NAME = "ManagerController.cs";

        [HttpGet("{id}")]
        public async Task<IActionResult> GetEmployeeByIdAsync(int id, [FromQuery] string timeZoneId = "UTC")
        {
            var METHOD_NAME = $"GET api/manager/employees/{id}";

            try
            {
                var employee = await _db.Employees.FindAsync(id);
                if (employee == null)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Сотрудник не найден");
                    return NotFound(new MessageResponse(false, "Сотрудник не найден"));
                }

                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешно получен сотрудник");
                return Ok(new EmployeeDto(employee, timeZone));
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllEmployeesAsync([FromQuery] string timeZoneId = "UTC")
        {
            var METHOD_NAME = $"GET api/manager/employees";

            try
            {
                var employees = await _db.Employees.AsNoTracking().ToListAsync();

                if (employees == null || employees.Count == 0)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Сотрудники не найдены");
                    return NotFound(new MessageResponse(false, "Сотрудники не найдены"));
                }

                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешно получены все сотрудники");
                return Ok(employees.Select(e => new EmployeeDto(e, timeZone)).ToList());
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEmployeeAsync(int id, [FromBody] UpdateEmployeeRequest request)
        {
            var METHOD_NAME = $"PUT api/manager/employees/{id}";

			var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    var employee = await _db.Employees.FindAsync(id);

                    if (employee == null)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Сотрудник не найден");
                        return NotFound(new MessageResponse(false, "Сотрудник не найден"));
                    }

                    employee.Name = request.Name ?? employee.Name;
                    employee.Surname = request.Surname ?? employee.Surname;
                    employee.Patronymic = request.Patronymic ?? employee.Patronymic;
                    employee.JobTitle = request.JobTitle ?? employee.JobTitle;

                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Информация о сотруднике успешно обновлена");
                    return Ok(new MessageResponse(true, "Информация о сотруднике успешно обновлена"));
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                    return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
                }
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEmployeeAsync(int id)
        {
            var METHOD_NAME = $"DELETE api/manager/employees/{id}";

			var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    var employee = await _db.Employees.FindAsync(id);
                    if (employee == null)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Сотрудник не найден");
                        return NotFound(new MessageResponse(false, "Сотрудник не найден"));
                    }

                    var user = await _db.Users.FindAsync(employee.UserId);
                    if (user == null)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пользователь не найден");
                        return NotFound(new MessageResponse(false, "Пользователь не найден"));
                    }

                    _db.Users.Remove(user);

                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Сотрудник успешно удалён");
                    return Ok(new MessageResponse(true, "Сотрудник успешно удалён"));
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                    return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
                }
            });
        }

        [HttpPost("search")]
        public async Task<IActionResult> SearchEmployeeAsync([FromBody] SearchEmployeeRequest options)
        {
            var METHOD_NAME = $"POST api/manager/employees/search";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Поиск сотрудников");

                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZoneId);

                var query = _db.Employees.AsQueryable();

                if (!string.IsNullOrEmpty(options.SearchTerm))
                {
                    var term = options.SearchTerm.Trim();
                    query = query.Where(e =>
                        EF.Functions.Like(e.Surname, $"%{term}%") ||
                        EF.Functions.Like(e.Name, $"%{term}%") ||
                        EF.Functions.Like(e.Patronymic, $"%{term}%") ||
                        EF.Functions.Like(e.JobTitle, $"%{term}%"));
                }

                query = options.SortBy switch
                {
                    "name" => options.SortOrder == "desc"
                        ? query.OrderByDescending(e => e.Name)
                        : query.OrderBy(e => e.Name),
                    "surname" => options.SortOrder == "desc"
                        ? query.OrderByDescending(e => e.Surname)
                        : query.OrderBy(e => e.Surname),
                    "jobTitle" => options.SortOrder == "desc"
                        ? query.OrderByDescending(e => e.JobTitle)
                        : query.OrderBy(e => e.JobTitle),
                    _ => query.OrderBy(e => e.Surname)
                };

                var totalItems = await query.CountAsync();
                var employees = await query.Skip((options.Page - 1) * options.PageSize).Take(options.PageSize).ToListAsync();

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный поиск сотрудников");

                return Ok(new SearchResponse<EmployeeDto>(true, "Успешный поиск сотрудников")
                {
                    TotalItems = totalItems,
                    Page = options.Page,
                    PageSize = options.PageSize,
                    Items = [.. employees.Select(e => new EmployeeDto(e, timeZone))]
                });
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }
    }
}
