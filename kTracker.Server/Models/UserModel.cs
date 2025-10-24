using System.ComponentModel.DataAnnotations;

namespace kTracker.Server.Models
{
    /// <summary>
    /// Определяет учётные данные пользователей.
    /// Предназначен для хранения в базе данных.
    /// </summary>
    public class UserModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Username { get; set; } = null!;

        [Required]
        public string PasswordHash { get; set; } = null!;

        [Required]
        public UserRole Role { get; set; }

        public EmployeeModel? Employee { get; set; }
    }
}
