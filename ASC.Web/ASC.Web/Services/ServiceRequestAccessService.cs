using System.Security.Claims;
using ASC.Model;
using Microsoft.AspNetCore.Identity;

namespace ASC.Web.Services
{
    public class ServiceRequestAccessService : IServiceRequestAccessService
    {
        private readonly UserManager<IdentityUser> _userManager;

        public ServiceRequestAccessService(UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<string> GetCurrentUserEmailAsync(ClaimsPrincipal user)
        {
            var identityUser = await _userManager.GetUserAsync(user);

            return identityUser?.Email
                ?? user.Identity?.Name
                ?? string.Empty;
        }

        public async Task<string> GetCurrentUserIdAsync(ClaimsPrincipal user)
        {
            var identityUser = await _userManager.GetUserAsync(user);

            return identityUser?.Id
                ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? string.Empty;
        }

        public async Task<bool> CanAccessServiceRequestAsync(
            ClaimsPrincipal user,
            ServiceRequest serviceRequest)
        {
            if (user.Identity?.IsAuthenticated != true)
            {
                return false;
            }

            if (user.IsInRole("Admin"))
            {
                return true;
            }

            var currentEmail = await GetCurrentUserEmailAsync(user);

            if (string.IsNullOrWhiteSpace(currentEmail))
            {
                return false;
            }

            if (user.IsInRole("Engineer"))
            {
                return EqualsEmail(serviceRequest.ServiceEngineer, currentEmail)
                    || EqualsEmail(serviceRequest.AssignedTo, currentEmail);
            }

            return EqualsEmail(serviceRequest.CustomerEmail, currentEmail)
                || EqualsEmail(serviceRequest.RequestedBy, currentEmail);
        }

        private static bool EqualsEmail(string? left, string right)
        {
            return !string.IsNullOrWhiteSpace(left)
                && left.Equals(right, StringComparison.OrdinalIgnoreCase);
        }
    }
}
