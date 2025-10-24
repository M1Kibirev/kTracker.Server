using kTracker.Server.Models;

namespace kTracker.Server.Requests
{
    public class CreateEmployeeRequest : CreateUserRequest
    {
        public string Name { get; set; } = null!;
        public string Surname { get; set; } = null!;
        public string Patronymic { get; set; } = null!;
        public string JobTitle { get; set; } = null!;
    }
}
