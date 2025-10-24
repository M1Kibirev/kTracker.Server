using System.ComponentModel.DataAnnotations;

namespace kTracker.Server.Models
{
    /// <summary>
    /// Определяет данные смены.
    /// Предназначен для хранения в базе данных.
    /// </summary>
    public class ShiftModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        public DateTimeOffset StartTime { get; set; }

        [Required]
        public DateTimeOffset EndTime { get; set; }

        public EmployeeModel Employee { get; set; } = null!;
    }
}
