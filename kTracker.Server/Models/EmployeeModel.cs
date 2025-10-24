using System.ComponentModel.DataAnnotations;

namespace kTracker.Server.Models
{
    /// <summary>
    /// Определяет персональные данные сотрудников.
    /// Предназначен для хранения в базе данных.
    /// </summary>
    public class EmployeeModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Surname { get; set; } = string.Empty;

        [Required]
        public string Patronymic { get; set; } = string.Empty;

        [Required]
        public string JobTitle { get; set; } = string.Empty;

        [Required]
        public double Latitude { get; set; }

        [Required]
        public double Longitude { get; set; }

        public DateTimeOffset? UpdateTime { get; set; }

        public string? RefreshToken { get; set; } = null!;

        public UserModel User { get; set; } = null!;

        public ICollection<ShiftModel> Shifts { get; set; } = [];

        public string GetFullName() => $"{Surname} {Name} {Patronymic}";
    }
}
