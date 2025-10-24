using System.Linq;
using kTracker.Server.Configuration;
using kTracker.Server.Data;
using kTracker.Server.DTOs;
using kTracker.Server.Models;
using kTracker.Server.Requests;
using kTracker.Server.Responses;
using kTracker.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace kTracker.Server.Controllers
{
    [Route("api/manager/shifts")]
    [ApiController]
    [User(UserRole.Admin, UserRole.Manager)]
    public class ShiftController(AppDbContext db) : ControllerBase
    {
        private readonly AppDbContext _db = db;

        private const string CLASS_NAME = "ShiftController.cs";

        [HttpGet("{id}")]
        public async Task<IActionResult> GetShiftByIdAsync(int id, [FromQuery] string timeZoneId = "UTC")
        {
            var METHOD_NAME = $"GET api/manager/shifts/{id}";

            try
            {
                var shift = await _db.Shifts
                    .Include(s => s.Employee)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (shift == null)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Смена не найдена");
                    return NotFound(new MessageResponse(false, "Смена не найдена"));
                }

                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешно получена смена");

                return Ok(new ShiftDto(shift, timeZone));
            }
            catch (TimeZoneNotFoundException)
            {
                return BadRequest(new MessageResponse(false, $"Часовой пояс '{timeZoneId}' не найден"));
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllShiftsAsync([FromQuery] string timeZoneId = "UTC")
        {
            var METHOD_NAME = $"GET api/manager/shifts";

            try
            {
                var shifts = await _db.Shifts
                    .Include(s => s.Employee)
                    .AsNoTracking()
                    .ToListAsync();

                if (shifts == null || shifts.Count == 0)
                {
                    LoggerManager.Warning("| {0,-25} | {1,-40}", CLASS_NAME, "Смены не найдены");
                    return NotFound(new MessageResponse(false, "Смены не найдены"));
                }

                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

                var shiftsDto = shifts.Select(s => new ShiftDto(s, timeZone)).ToList();

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешно получены все смены");
                return Ok(shiftsDto);
            }
            catch (TimeZoneNotFoundException)
            {
                return BadRequest(new MessageResponse(false, $"Часовой пояс '{timeZoneId}' не найден"));
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }


        [HttpPost]
        public async Task<IActionResult> CreateShiftAsync([FromBody] CreateShiftRequest request)
        {
            var METHOD_NAME = $"POST api/manager/shifts";

			var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    var employee = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == request.EmployeeId);

                    if (employee == null)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Сотрудник не найден");
                        return NotFound(new MessageResponse(false, "Сотрудник не найден"));
                    }

                    var hasOverlap = await _db.Shifts.AnyAsync(s =>
                        s.EmployeeId == request.EmployeeId &&
                        ((request.StartTime >= s.StartTime && request.StartTime < s.EndTime) ||
                         (request.EndTime > s.StartTime && request.EndTime <= s.EndTime) ||
                         (request.StartTime <= s.StartTime && request.EndTime >= s.EndTime)));

                    if (hasOverlap)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пересечение смен при создании");
                        return BadRequest(new MessageResponse(false, "Смена пересекается с существующей"));
                    }

                    var shift = new ShiftModel
                    {
                        EmployeeId = request.EmployeeId,
                        StartTime = request.StartTime,
                        EndTime = request.EndTime
                    };

                    await _db.Shifts.AddAsync(shift);
                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Смена успешно создана");
                    return Ok(new MessageResponse(true, "Смена успешно создана"));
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

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateShiftAsync(int id, [FromBody] UpdateShiftRequest request)
        {
            var METHOD_NAME = $"PUT api/manager/shifts/{id}";

			var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    var shift = await _db.Shifts.FindAsync(id);

                    if (shift == null)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Смена не найдена");
                        return NotFound(new MessageResponse(false, "Смена не найдена"));
                    }

                    var hasOverlap = await _db.Shifts.AnyAsync(s =>
                        s.Id != id &&
                        s.EmployeeId == request.EmployeeId &&
                        ((request.StartTime >= s.StartTime && request.StartTime < s.EndTime) ||
                            (request.EndTime > s.StartTime && request.EndTime <= s.EndTime) ||
                            (request.StartTime <= s.StartTime && request.EndTime >= s.EndTime)));

                    if (hasOverlap)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пересечение смен при обновлении");
                        return BadRequest(new MessageResponse(false, "Смена пересекается с существующей"));
                    }

                    shift.EmployeeId = request.EmployeeId;
                    shift.StartTime = request.StartTime;
                    shift.EndTime = request.EndTime;

                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Смена успешно обновлена");
                    return Ok(new MessageResponse(true, "Смена успешно обновлена"));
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
        public async Task<IActionResult> DeleteShiftAsync(int id)
        {
            var METHOD_NAME = $"DELETE api/manager/shifts/{id}";

			var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    var shift = await _db.Shifts.FindAsync(id);
                    if (shift == null)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Смена не найдена");
                        return NotFound(new MessageResponse(false, "Смена не найдена"));
                    }

                    _db.Shifts.Remove(shift);
                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Смена успешно удалена");
                    return Ok(new MessageResponse(false, "Смена успешно удалена"));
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
        public async Task<IActionResult> SearchShiftsAsync([FromBody] SearchShiftRequest options)
        {
            var METHOD_NAME = $"POST api/manager/shifts/search";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Поиск смен");

                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZoneId);

                var query = _db.Shifts.Include(s => s.Employee).AsQueryable();

                var shifts = await query.ToListAsync();

                foreach (var shift in shifts)
                {
                    shift.StartTime = TimeZoneInfo.ConvertTime(shift.StartTime, timeZone);
                    shift.EndTime = TimeZoneInfo.ConvertTime(shift.EndTime, timeZone);
                }

                if (!string.IsNullOrWhiteSpace(options.SearchTerm))
                {
                    var term = options.SearchTerm.Trim();

                    shifts = [.. shifts.Where(s =>
                        s.EmployeeId.ToString().Contains(term) ||
                        s.Employee.Surname.Contains(term) ||
                        s.StartTime.ToString("yyyy-MM-dd HH:mm:ss").Contains(term) ||
                        s.EndTime.ToString("yyyy-MM-dd HH:mm:ss").Contains(term)
                    )];
                }

                var sortedShifts = options.SortBy switch
                {
                    "startTime" => options.SortOrder == "desc"
                        ? shifts.OrderByDescending(s => s.StartTime)
                        : shifts.OrderBy(s => s.StartTime),
                    "employee" => options.SortOrder == "desc"
                        ? shifts.OrderByDescending(s => s.Employee.Surname)
                        : shifts.OrderBy(s => s.Employee.Surname),
                    _ => shifts.OrderBy(s => s.StartTime)
                };

                var totalItems = sortedShifts.Count();
                var pagedShifts = sortedShifts
                    .Skip((options.Page - 1) * options.PageSize)
                    .Take(options.PageSize)
                    .ToList();

                var shiftDtos = pagedShifts.Select(s => new ShiftDto(s, timeZone)).ToList();

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный поиск смен");

                return Ok(new SearchResponse<ShiftDto>(true, "Успешный поиск смен")
                {
                    TotalItems = totalItems,
                    Page = options.Page,
                    PageSize = options.PageSize,
                    Items = shiftDtos
                });
            }
            catch (TimeZoneNotFoundException ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Часовой пояс не найден");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return BadRequest(new MessageResponse(false, $"Часовой пояс не найден"));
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
