using kTracker.Server.Models;

namespace kTracker.Server.DTOs
{
    /// <summary>
    /// Преобразует UserModel в DTO.
    /// Предназначен для передачи по сети.
    /// </summary>
    public class UserDto(UserModel model)
    {
        public int Id { get; set; } = model.Id;
        public string Username { get; set; } = model.Username;
        public UserRole Role { get; set; } = model.Role;
    }
}
