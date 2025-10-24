namespace kTracker.Server.Responses
{
    public class EmployeeAuthResponse(bool success, string message, string accessToken, string refreshToken)
    {
		public bool Success { get; set; } = success;
		public string Message { get; set; } = message;
		public string AccessToken { get; set; } = accessToken;
        public string RefreshToken { get; set; } = refreshToken;
    }
}
