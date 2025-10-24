using kTracker.Server.Models;
using Microsoft.AspNetCore.Authorization;
using System.Data;

namespace kTracker.Server.Configuration
{
    /// <summary>
    /// Инициализирует AuthorizeAttribute значениями типа enum.
    /// </summary>
    public class UserAttribute : AuthorizeAttribute
    {
        public UserAttribute(params UserRole[] roles)
        {
            Roles = string.Join(",", roles.Select(r => r.ToString()));
        }
    }
}
