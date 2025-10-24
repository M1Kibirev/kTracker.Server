namespace kTracker.Server.Responses
{
    public class NextShiftResponse(bool success, string message, DateTimeOffset nextShiftStartTime, DateTimeOffset nextShiftEndTime)
    {
        public bool Success { get; set; } = success;
        public string Message { get; set; } = message;
        public DateTimeOffset NextShiftStartTime { get; set; } = nextShiftStartTime;
        public DateTimeOffset NextShiftEndTime { get; set; } = nextShiftEndTime;
    }
}
