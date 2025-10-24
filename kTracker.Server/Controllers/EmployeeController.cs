using System.Security.Claims;
using kTracker.Server.Configuration;
using kTracker.Server.Data;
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
    [Route("api/employee")]
    [ApiController]
    [User(UserRole.Employee)]
    public class EmployeeController(AppDbContext db) : ControllerBase
    {
        private readonly AppDbContext _db = db;

        private const string CLASS_NAME = "EmployeeController.cs";

        [HttpPut("location")]
        public async Task<IActionResult> SendLocationAsync([FromBody] UpdateLocationRequest request)
        {
            var METHOD_NAME = "PUT api/employee/location";

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка аутентификации");
                return Unauthorized(new MessageResponse(false, "Ошибка аутентификации"));
            }

            var employee = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Профиль сотрудника не найден");
                return NotFound(new MessageResponse(false, "Профиль сотрудника не найден"));
            }

            if (request.Latitude < -90 || request.Latitude > 90 || request.Longitude < -180 || request.Longitude > 180)
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Получены невалидные координаты");
                return BadRequest(new MessageResponse(false, "Получены невалидные координаты"));
            }

            try
            {
                employee.Latitude = request.Latitude;
                employee.Longitude = request.Longitude;
                employee.UpdateTime = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync();

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Местоположение обновлено");
                return Ok(new MessageResponse(true, "Местоположение обновлено"));
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpGet("next-shift")]
        public async Task<IActionResult> GetNextShiftAsync()
        {
            var METHOD_NAME = "PUT api/employee/next-shift";

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Ошибка аутентификации");
                return Unauthorized(new MessageResponse(false, "Ошибка аутентификации"));
            }

            var employee = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Профиль сотрудника не найден");
                return NotFound(new MessageResponse(false, "Профиль сотрудника не найден"));
            }

            try
            {
                var currentTime = DateTime.UtcNow;
                var nextShift = await _db.Shifts
                    .Where(s => s.EmployeeId == employee.Id &&
                               (s.StartTime > currentTime ||
                                (s.StartTime <= currentTime && s.EndTime > currentTime)))
                    .OrderBy(s => s.StartTime)
                    .FirstOrDefaultAsync();

                if (nextShift != null)
                {
                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Следующая смена успешно получена");
                    return Ok(new NextShiftResponse(true, "Следующая смена успешно получена", nextShift.StartTime, nextShift.EndTime));
                }
                else
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Следующая смена не найдена");
                    return NotFound(new MessageResponse(false, "Следующая смена не найдена"));
                }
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
