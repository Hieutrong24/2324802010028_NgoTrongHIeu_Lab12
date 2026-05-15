using System.Security.Claims;
using ASC.Model;

namespace ASC.Web.Services
{
    public interface IServiceRequestAccessService
    {
        Task<string> GetCurrentUserEmailAsync(ClaimsPrincipal user);

        Task<string> GetCurrentUserIdAsync(ClaimsPrincipal user);

        Task<bool> CanAccessServiceRequestAsync(
            ClaimsPrincipal user,
            ServiceRequest serviceRequest);
    }
}
