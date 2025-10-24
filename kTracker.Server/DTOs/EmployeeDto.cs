using kTracker.Server.Models;

namespace kTracker.Server.DTOs
{
    /// <summary>
    /// Преобразует EmployeeModel в DTO.
    /// Предназначен для передачи по сети.
    /// </summary>
    public class EmployeeDto(EmployeeModel model, TimeZoneInfo targetTimeZone)
    {
        public int Id { get; set; } = model.Id;
        public string Name { get; set; } = model.Name;
        public string Surname { get; set; } = model.Surname;
        public string Patronymic { get; set; } = model.Patronymic;
        public string JobTitle { get; set; } = model.JobTitle;
        public double Latitude { get; set; } = model.Latitude;
        public double Longitude { get; set; } = model.Longitude;
        public DateTimeOffset? UpdateTime { get; set; } = model.UpdateTime.HasValue ? TimeZoneInfo.ConvertTime((DateTimeOffset)model.UpdateTime!, targetTimeZone) : null;
    }
}
