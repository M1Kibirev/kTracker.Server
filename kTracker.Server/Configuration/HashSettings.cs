namespace kTracker.Server.Configuration
{
    /// <summary>
    /// Предназначен для настроек хэширования.
    /// </summary>
    public class HashSettings
    {
        public int SaltSize { get; set; }
        public int HashSize { get; set; }
        public int Iterations { get; set; }
    }
}