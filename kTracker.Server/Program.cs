
using System.Security.Claims;
using kTracker.Server.Configuration;
using kTracker.Server.Data;
using kTracker.Server.Models;
using kTracker.Server.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Serilog;

namespace kTracker.Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Настройка логирования
            LoggerManager.ConfigureLogger();
            builder.Host.UseSerilog();

            LoggerManager.Information("Program.cs", "Инициализация: LoggerService");

            // Настройка базы данных
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
                    npgslOptions => npgslOptions.EnableRetryOnFailure()));

            LoggerManager.Information("Program.cs", "Инициализация: PostgreSql");

            // Настройки сервисов
            builder.Services.Configure<TokenSettings>(builder.Configuration.GetSection("TokenSettings"));
            builder.Services.AddSingleton(sp =>
            {
                var jwtSettings = sp.GetRequiredService<IOptions<TokenSettings>>().Value;
                return new TokenService(
                    jwtSettings.SecretKey,
                    jwtSettings.Lifetime,
                    jwtSettings.ValidIssuer,
                    jwtSettings.ValidAudience
                    );
            });

            LoggerManager.Information("Program.cs", "Инициализация: TokenService");

            builder.Services.Configure<HashSettings>(builder.Configuration.GetSection("HashSettings"));
            builder.Services.AddSingleton(sp =>
            {
                var hashSettings = sp.GetRequiredService<IOptions<HashSettings>>().Value;
                return new HashService(
                    hashSettings.SaltSize,
                    hashSettings.HashSize,
                    hashSettings.Iterations
                    );
            });

            LoggerManager.Information("Program.cs", "Инициализация: HashService");

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // Настройка аутентификации
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    var jwtSettings = builder.Configuration.GetSection("TokenSettings").Get<TokenSettings>()
                        ?? throw new Exception("Некорректные параметры JWT в файле appsettings.json");
                    var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(jwtSettings.SecretKey));

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = jwtSettings.ValidateIssuer,
                        ValidateAudience = jwtSettings.ValidateAudience,
                        ValidateLifetime = jwtSettings.ValidateLifetime,
                        ValidateIssuerSigningKey = jwtSettings.ValidateIssuerSigningKey,
                        ValidIssuer = jwtSettings.ValidIssuer,
                        ValidAudience = jwtSettings.ValidAudience,
                        IssuerSigningKey = securityKey,
                        ClockSkew = TimeSpan.FromSeconds(jwtSettings.ClockSkewSeconds),
                        RoleClaimType = ClaimTypes.Role
                    };
                });

            LoggerManager.Information("Program.cs", "Инициализация: JwtAuthentication");

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Инициализация администратора
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var hashService = scope.ServiceProvider.GetRequiredService<HashService>();

                var adminSettings = builder.Configuration.GetSection("AdminSettings").Get<AdminSettings>();

                if (adminSettings != null
                    && !string.IsNullOrWhiteSpace(adminSettings.Username)
                    && !string.IsNullOrWhiteSpace(adminSettings.Password))
                {
                    if (!db.Users.Any())
                    {
                        db.Users.Add(new UserModel
                        {
                            Username = adminSettings.Username,
                            PasswordHash = hashService.HashPassword(adminSettings.Password),
                            Role = UserRole.Admin
                        });

                        db.SaveChanges();

                        LoggerManager.Information("Program.cs", "Суперадминистратор создан");
                    }
                }
            }

            app.UseHttpsRedirection();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            app.Run();
        }
    }
}
