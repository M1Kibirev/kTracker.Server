namespace kTracker.Server.Requests
{
    public class CreateShiftRequest
    {
        public int EmployeeId { get; set; }

        private DateTimeOffset _startTime;
        private DateTimeOffset _endTime;

        public DateTimeOffset StartTime
        {
            get => _startTime;
            set => _startTime = value.ToUniversalTime();
        }

        public DateTimeOffset EndTime
        {
            get => _endTime;
            set => _endTime = value.ToUniversalTime();
        }
    }
}
