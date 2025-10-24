using kTracker.Server.Configuration;
using System.Security.Claims;
using kTracker.Server.Data;
using kTracker.Server.Models;
using kTracker.Server.Requests;
using kTracker.Server.Responses;
using kTracker.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Microsoft.AspNetCore.Authorization;

namespace kTracker.Server.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController(TokenService tokenService,
        HashService hashService, AppDbContext db) : ControllerBase
    {
        private readonly TokenService _tokenService = tokenService;

        private readonly HashService _hashService = hashService;

        private readonly AppDbContext _db = db;

        private const string CLASS_NAME = "AuthController.cs";

        [HttpPost("login/user")]
        public async Task<IActionResult> LoginUserAsync([FromBody] LoginRequest request)
        {
            const string METHOD_NAME = "POST api/auth/login/user";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Попытка входа пользователя");

                var dummyHash = _hashService.HashPassword(Guid.NewGuid().ToString());
                var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == request.Username);

                var passwordHash = user?.PasswordHash ?? dummyHash;

                if (user == null || !_hashService.VerifyPassword(request.Password, passwordHash))
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Неверный логин или пароль");
                    return Unauthorized(new MessageResponse(false, "Неверный логин или пароль"));
                }

                if (user.Role == UserRole.Employee)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Попытка входа сотрудника через пользовательский метод");
                    return BadRequest(new MessageResponse(false, "Для сотрудников используйте метод входа для сотрудников"));
                }

                var accessToken = _tokenService.GenerateAccessToken(user);

                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный вход пользователя");
                return Ok(new UserAuthResponse(true, "Вы успешно авторизовались", accessToken));
            }
            catch (Exception ex)
            {
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Необработанное исключение");
                LoggerManager.Error(CLASS_NAME, METHOD_NAME, ex.Message);
                return StatusCode(500, new MessageResponse(false, "Внутренняя ошибка сервера"));
            }
        }

        [HttpPost("login/employee")]
        public async Task<IActionResult> LoginEmployeeAsync([FromBody] LoginRequest request)
        {
            const string METHOD_NAME = "POST api/auth/login/employee";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Попытка входа сотрудника");

                var dummyHash = _hashService.HashPassword(Guid.NewGuid().ToString());
                var user = await _db.Users.Include(u => u.Employee)
                    .FirstOrDefaultAsync(u => u.Username == request.Username);

                var passwordHash = user?.PasswordHash ?? dummyHash;

                if (user == null || !_hashService.VerifyPassword(request.Password, passwordHash))
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Неверный логин или пароль");
                    return Unauthorized(new MessageResponse(false, "Неверный логин или пароль"));
                }

                if (user.Role != UserRole.Employee)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Попытка входа пользователя через метод для сотрудников");
                    return BadRequest(new MessageResponse(false, "Для пользователей используйте метод входа для пользователей"));
                }

                if (user.Employee == null)
                {
                    LoggerManager.Error(CLASS_NAME, METHOD_NAME, "Личные данные о сотруднике не найдены");
                    return BadRequest(new MessageResponse(false, "Личные данные о сотруднике не найдены"));
                }

                var strategy = _db.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync<IActionResult>(async () =>
                {
                    await using var transaction = await _db.Database.BeginTransactionAsync();
                    try
                    {
                        var accessToken = _tokenService.GenerateAccessToken(user);
                        var refreshToken = _tokenService.GenerateRefreshToken();

                        user.Employee.RefreshToken = refreshToken;
                        await _db.SaveChangesAsync();
                        await transaction.CommitAsync();

                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Успешный вход сотрудника");
                        return Ok(new EmployeeAuthResponse(true, "Вы успешно авторизовались", accessToken, refreshToken));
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

        [HttpPost("register/user")]
        [User(UserRole.Admin, UserRole.Manager)]
        public async Task<IActionResult> RegisterUserAsync([FromBody] CreateUserRequest request)
        {
            var METHOD_NAME = "POST api/auth/register/user";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Попытка регистрации пользователя");

                if (await _db.Users.AnyAsync(u => u.Username == request.Username))
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пользователя с таким именем уже существует");
                    return Conflict(new MessageResponse(false, "Пользователя с таким именем уже существует"));
                }

                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdClaim, out int userId))
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Невалидный токен");
                    return Unauthorized(new MessageResponse(false, "Невалидный токен"));
                }

                var currentUser = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (currentUser == null)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Авторизованный пользователь не найден");
                    return NotFound(new MessageResponse(false, "Авторизованный пользователь не найден"));
                }

                if (currentUser.Role >= request.Role)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Попытка создать пользователя с недопустимой ролью");
                    return StatusCode(403, new MessageResponse(false, "Вы не можете создавать пользователей с такой ролью"));
                }

                var strategy = _db.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync<IActionResult>(async () =>
                {
                    await using var transaction = await _db.Database.BeginTransactionAsync();
                    try
                    {
                        var user = new UserModel
                        {
                            Username = request.Username,
                            PasswordHash = _hashService.HashPassword(request.Password),
                            Role = request.Role
                        };

                        _db.Users.Add(user);
                        await _db.SaveChangesAsync();
                        await transaction.CommitAsync();

                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Пользователь успешно зарегистрирован");
                        return Ok(new MessageResponse(true, "Пользователь успешно зарегистрирован"));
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

        [HttpPost("register/employee")]
        [User(UserRole.Admin, UserRole.Manager)]
        public async Task<IActionResult> RegisterEmployeeAsync([FromBody] CreateEmployeeRequest request)
        {
            var METHOD_NAME = "POST api/auth/register/employee";

            try
            {
                LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Попытка регистрации сотрудника");

                if (await _db.Users.AnyAsync(u => u.Username == request.Username))
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пользователь с таким именем уже существует");
                    return Conflict(new MessageResponse(false, "Пользователь с таким именем уже существует"));
                }

                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdClaim, out int userId))
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Невалидный токен");
                    return Unauthorized(new MessageResponse(false, "Неверный токен"));
                }

                var currentUser = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (currentUser == null)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Авторизованный пользователь не найден");
                    return NotFound(new MessageResponse(false, "Авторизованный пользователь не найден"));
                }

                if (currentUser.Role >= request.Role)
                {
                    LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Попытка создать сотрудника с недопустимой ролью");
                    return StatusCode(403, new MessageResponse(false, "Вы не можете создавать пользователей с такой ролью"));
                }

                var strategy = _db.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync<IActionResult>(async () =>
                {
                    await using var transaction = await _db.Database.BeginTransactionAsync();
                    try
                    {
                        var user = new UserModel
                        {
                            Username = request.Username,
                            PasswordHash = _hashService.HashPassword(request.Password),
                            Role = request.Role
                        };

                        _db.Users.Add(user);

                        var employee = new EmployeeModel
                        {
                            User = user,
                            Name = request.Name!,
                            Surname = request.Surname!,
                            Patronymic = request.Patronymic!,
                            JobTitle = request.JobTitle!
                        };

                        _db.Employees.Add(employee);
                        await _db.SaveChangesAsync();
                        await transaction.CommitAsync();

                        LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Сотрудник успешно зарегистрирован");
                        return Ok(new MessageResponse(true, "Пользователь успешно зарегистрирован"));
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

        [HttpPut("me/password")]
        public async Task<IActionResult> ChangePasswordAsync([FromBody] ChangePasswordRequest request)
        {
            var METHOD_NAME = "PUT api/auth/me/password";

            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Не удалось идентифицировать пользователя");
                return Unauthorized(new MessageResponse(false, "Не удалось идентифицировать пользователя"));
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Пользователь не найден");
                return Unauthorized(new MessageResponse(false, "Пользователь не найден"));
            }

            var dummyHash = _hashService.HashPassword(Guid.NewGuid().ToString());
            var passwordHash = user.PasswordHash ?? dummyHash;

            if (!_hashService.VerifyPassword(request.OldPassword, passwordHash))
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Неверный текущий пароль");
                return BadRequest(new MessageResponse(false, "Неверный текущий пароль"));
            }

            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    user.PasswordHash = _hashService.HashPassword(request.NewPassword);
                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Пароль успешно изменён");
                    return Ok(new MessageResponse(true, "Пароль успешно изменён"));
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

        [HttpPut("me/token")]
        public async Task<IActionResult> RefreshTokenAsync([FromBody] TokenRequest request)
        {
            var METHOD_NAME = "PUT api/auth/me/token";

            if (string.IsNullOrEmpty(request.RefreshToken))
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Отсутствует refresh-токен");
                return BadRequest(new MessageResponse(false, "Refresh-токен обязателен"));
            }

            var principal = _tokenService.GetPrincipalFromExpiredToken(Request.Headers.Authorization!);
            if (principal == null)
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Невалидный access-токен");
                return Unauthorized(new MessageResponse(false, "Невалидный access-токен"));
            }

            if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Не удалось идентифицировать пользователя");
                return Unauthorized(new MessageResponse(false, "Пользователь не найден"));
            }

            var user = await _db.Users
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.Id == userId &&
                                        u.Employee != null &&
                                        u.Employee.RefreshToken == request.RefreshToken);

            if (user == null)
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Неверный refresh-токен");
                return Unauthorized(new MessageResponse(false, "Неверный refresh-токен"));
            }

            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    var newAccessToken = _tokenService.GenerateAccessToken(user);
                    var newRefreshToken = _tokenService.GenerateRefreshToken();

                    user.Employee!.RefreshToken = newRefreshToken;

                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Токены успешно обновлены");
                    return Ok(new TokenResponse(true, "Токены успешно обновлены", newAccessToken, newRefreshToken));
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

        [HttpDelete("me/logout")]
        [User(UserRole.Employee)]
        public async Task<IActionResult> LogoutAsync()
        {
            var METHOD_NAME = "PUT api/auth/me/logout";

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            {
                LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Неверный токен авторизации");
                return Unauthorized(new MessageResponse(false, "Неверный токен авторизации"));
            }

            var strategy = _db.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                try
                {
                    var user = await _db.Users
                        .Include(u => u.Employee)
                        .FirstOrDefaultAsync(u => u.Id == userId && u.Role == UserRole.Employee);

                    if (user?.Employee == null)
                    {
                        LoggerManager.Warning(CLASS_NAME, METHOD_NAME, "Профиль сотрудника не найден");
                        return NotFound(new MessageResponse(false, "Профиль сотрудника не найден"));
                    }

                    user.Employee.RefreshToken = null;
                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    LoggerManager.Information(CLASS_NAME, METHOD_NAME, "Пользователь успешно вышел из системы");
                    return Ok(new MessageResponse(true, "Вы успешно вышли из системы"));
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

        [HttpGet("me/validate")]
        [Authorize]
        public IActionResult ValidateToken()
        {
            LoggerManager.Information(CLASS_NAME, "GET api/auth/me/validate", "Проверка валидности токена");
            return Ok();
        }
    }
}
