using kTracker.Server.Configuration;
using kTracker.Server.Data;
using kTracker.Server.DTOs;
using kTracker.Server.Models;
using kTracker.Server.Responses;
using kTracker.Server.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace kTracker.Server.Controllers
{
    [Route("api/admin/users")]
    [ApiController]
    [User(UserRole.Admin)]
    public class AdminController(AppDbContext db) : ControllerBase
    {
        private readonly AppDbContext _db = db;
        private const string CLASS_NAME = "AdminController.cs";

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserByIdAsync(int id)
        {
            var METHOD_NAME = $"GET api/admin/users/{id}";

            try
            {
                var user = await _db.Users.FindAsync(id);

                if (user == null)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пользователь не найден");
                    return NotFound(new MessageResponse(false, "Пользователь не найден"));
                }

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Пользователь получен");
                return Ok(new UserDto(user));
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllUsersAsync()
        {
            var METHOD_NAME = "GET api/admin/users";

            try
            {
                var users = await _db.Users.AsNoTracking().ToListAsync();

                if (users == null || users.Count == 0)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пользователи не найдены");
                    return NotFound(new MessageResponse(false, "Пользователи не найдены"));
                }

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Пользователи получены");
                return Ok(users.Select(u => new UserDto(u)).ToList());
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUserAsync(int id)
        {
            var METHOD_NAME = $"DELETE api/admin/users/{id}";

            try
            {
                var user = await _db.Users.FindAsync(id);

                if (user == null)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пользователь не найден");
                    return NotFound(new MessageResponse(false, "Пользователь не найден"));
                }

                var strategy = _db.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync<IActionResult>(async () =>
                {
                    await using var transaction = await _db.Database.BeginTransactionAsync();
                    try
                    {
                        if (user.Role == UserRole.Employee)
                        {
                            var employee = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == user.Id);

                            if (employee == null)
                            {
                                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Информация о сотруднике не найдена");
                                return NotFound(new MessageResponse(false, "Информация о сотруднике не найдена"));
                            }

                            _db.Employees.Remove(employee);
                            LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Удалена информация о сотруднике");
                        }

                        _db.Users.Remove(user);
                        await _db.SaveChangesAsync();
                        await transaction.CommitAsync();

                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Пользователь успешно удалён");
                        return Ok(new MessageResponse(false, "Пользователь успешно удалён"));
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
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }
    }
}