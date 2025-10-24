namespace kTracker.Server.Configuration
{
    /// <summary>
    /// Предназначен для настроек JWT.
    /// </summary>
    public class TokenSettings
    {
        public string SecretKey { get; set; } = string.Empty;
        public string ValidIssuer { get; set; } = string.Empty;
        public string ValidAudience { get; set; } = string.Empty;
        public bool ValidateIssuer { get; set; }
        public bool ValidateAudience { get; set; }
        public bool ValidateLifetime { get; set; }
        public bool ValidateIssuerSigningKey { get; set; }
        public int ClockSkewSeconds { get; set; }
        public int Lifetime { get; set; }
    }
}