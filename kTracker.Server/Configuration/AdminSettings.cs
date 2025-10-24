namespace kTracker.Server.Configuration
{
    /// <summary>
    /// Предназначен для хранения учётных данных и настроек администратора.
    /// </summary>
    public class AdminSettings
    {
        public string Username { get; set; } = null!;
        public string Password { get; set; } = null!;
    }
}
