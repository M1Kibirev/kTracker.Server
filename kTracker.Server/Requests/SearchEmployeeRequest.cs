namespace kTracker.Server.Requests
{
    public class SearchEmployeeRequest
    {
        public string SearchTerm { get; set; } = string.Empty;
        public string SortBy { get; set; } = "surname";
        public string SortOrder { get; set; } = "asc";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 100;
        public string TimeZoneId { get; set; } = "UTC";
    }
}
