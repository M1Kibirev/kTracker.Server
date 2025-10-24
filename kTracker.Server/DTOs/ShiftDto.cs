using kTracker.Server.Models;

namespace kTracker.Server.DTOs
{
    /// <summary>
    /// Преобразует ShiftModel в DTO.
    /// Предназначен для передачи по сети.
    /// </summary>
    public class ShiftDto(ShiftModel model, TimeZoneInfo targetTimeZone)
    {
        public int Id { get; set; } = model.Id;
        public int EmployeeId { get; set; } = model.EmployeeId;
        public string FullName { get; set; } = model.Employee.GetFullName();
        public DateTimeOffset StartTime { get; set; } = TimeZoneInfo.ConvertTime(model.StartTime, targetTimeZone);
        public DateTimeOffset EndTime { get; set; } = TimeZoneInfo.ConvertTime(model.EndTime, targetTimeZone);
        public string Status => CalculateStatus(model.StartTime, model.EndTime);

        private static string CalculateStatus(DateTimeOffset start, DateTimeOffset end)
        {
            var now = DateTimeOffset.UtcNow;

            if (now < start)
                return "Запланирована";
            if (now >= start && now <= end)
                return "Выполняется";
            else
                return "Завершена";
        }
    }
}
