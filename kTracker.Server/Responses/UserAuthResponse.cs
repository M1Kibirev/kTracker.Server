namespace kTracker.Server.Responses
{
    public class UserAuthResponse(bool success, string message, string accessToken)
    {
		public bool Success { get; set; } = success;
		public string Message { get; set; } = message;
		public string AccessToken { get; set; } = accessToken;
    }
}
