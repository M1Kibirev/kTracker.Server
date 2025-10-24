namespace kTracker.Server.Responses
{
    public class MessageResponse(bool success, string message)
    {
        public bool Success { get; set; } = success;
        public string Message { get; set; } = message;
    }
}
