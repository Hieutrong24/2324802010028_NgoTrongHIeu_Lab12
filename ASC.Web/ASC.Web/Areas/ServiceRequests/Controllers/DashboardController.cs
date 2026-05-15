using ASC.Business.Interfaces;
using ASC.Web.Areas.ServiceRequests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASC.Web.Areas.ServiceRequests.Controllers
{
    [Area("ServiceRequests")]
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IServiceRequestOperations _serviceRequestOperations;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public DashboardController(
            IServiceRequestOperations serviceRequestOperations,
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _serviceRequestOperations = serviceRequestOperations;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var model = await BuildDashboardViewModelAsync();
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAccountAccess(AccountAccessUpdateViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.UserId))
            {
                TempData["ErrorMessage"] = "Please select an account to update.";
                return RedirectToAction(nameof(Dashboard));
            }

            if (model.SelectedRoles == null || !model.SelectedRoles.Any())
            {
                TempData["ErrorMessage"] = "Please select at least one role.";
                return RedirectToAction(nameof(Dashboard));
            }

            var user = await _userManager.FindByIdAsync(model.UserId);

            if (user == null)
            {
                TempData["ErrorMessage"] = "Account not found.";
                return RedirectToAction(nameof(Dashboard));
            }

            var availableRoles = await GetAvailableRolesAsync();
            var selectedRoles = model.SelectedRoles
                .Where(role => availableRoles.Contains(role))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!selectedRoles.Any())
            {
                TempData["ErrorMessage"] = "Selected role is not valid.";
                return RedirectToAction(nameof(Dashboard));
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            var currentUser = await _userManager.GetUserAsync(User);
            var isCurrentUser = currentUser?.Id == user.Id;
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");

            if (isCurrentUser && currentRoles.Contains("Admin") &&
                !selectedRoles.Contains("Admin") && adminUsers.Count <= 1)
            {
                TempData["ErrorMessage"] = "Cannot remove the last Admin role from your own account.";
                return RedirectToAction(nameof(Dashboard));
            }

            if (isCurrentUser && !model.IsActive)
            {
                TempData["ErrorMessage"] = "Cannot deactivate your own account.";
                return RedirectToAction(nameof(Dashboard));
            }

            var rolesToRemove = currentRoles
                .Where(role => !selectedRoles.Contains(role))
                .ToList();

            var rolesToAdd = selectedRoles
                .Where(role => !currentRoles.Contains(role))
                .ToList();

            if (rolesToRemove.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

                if (!removeResult.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" ", removeResult.Errors.Select(error => error.Description));
                    return RedirectToAction(nameof(Dashboard));
                }
            }

            if (rolesToAdd.Any())
            {
                var addResult = await _userManager.AddToRolesAsync(user, rolesToAdd);

                if (!addResult.Succeeded)
                {
                    TempData["ErrorMessage"] = string.Join(" ", addResult.Errors.Select(error => error.Description));
                    return RedirectToAction(nameof(Dashboard));
                }
            }

            if (model.IsActive)
            {
                user.LockoutEnabled = false;
                user.LockoutEnd = null;
            }
            else
            {
                user.LockoutEnabled = true;
                user.LockoutEnd = DateTimeOffset.MaxValue;
            }

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", updateResult.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(Dashboard));
            }

            TempData["SuccessMessage"] = "Account permissions updated successfully.";
            return RedirectToAction(nameof(Dashboard));
        }

        private async Task<DashboardViewModel> BuildDashboardViewModelAsync()
        {
            var currentRole = GetCurrentRole();

            var currentUser = await _userManager.GetUserAsync(User);

            var currentUserEmail = currentUser?.Email
                ?? User.Identity?.Name
                ?? string.Empty;

            var serviceRequests = await _serviceRequestOperations
                .GetServiceRequestsByRoleAsync(currentRole, currentUserEmail);

            var model = new DashboardViewModel
            {
                ServiceRequests = serviceRequests,
                CurrentRole = currentRole,
                CurrentUserEmail = currentUserEmail,
                TotalRequests = serviceRequests.Count,
                NewRequests = serviceRequests.Count(x =>
                    x.Status != null &&
                    x.Status.Equals("New", StringComparison.OrdinalIgnoreCase)),
                InProgressRequests = serviceRequests.Count(x =>
                    x.Status != null &&
                    (
                        x.Status.Equals("InProgress", StringComparison.OrdinalIgnoreCase) ||
                        x.Status.Equals("In Progress", StringComparison.OrdinalIgnoreCase)
                    )),
                CompletedRequests = serviceRequests.Count(x =>
                    x.Status != null &&
                    x.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase)),
                CanManageAccounts = User.IsInRole("Admin")
            };

            if (model.CanManageAccounts)
            {
                model.AvailableRoles = await GetAvailableRolesAsync();
                model.Accounts = await GetAccountAccessListAsync();
            }

            return model;
        }

        private async Task<List<string>> GetAvailableRolesAsync()
        {
            var roles = await _roleManager.Roles
                .Select(role => role.Name ?? string.Empty)
                .Where(role => role != string.Empty)
                .ToListAsync();

            return roles
                .Concat(new[] { "Admin", "Engineer", "User" })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(role => role)
                .ToList();
        }

        private async Task<List<AccountAccessViewModel>> GetAccountAccessListAsync()
        {
            var users = await _userManager.Users
                .OrderBy(user => user.UserName)
                .ToListAsync();

            var accountAccessList = new List<AccountAccessViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                accountAccessList.Add(new AccountAccessViewModel
                {
                    Id = user.Id,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    IsActive = !(user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow),
                    Roles = roles.OrderBy(role => role).ToList()
                });
            }

            return accountAccessList;
        }

        private string GetCurrentRole()
        {
            if (User.IsInRole("Admin"))
            {
                return "Admin";
            }

            if (User.IsInRole("Engineer"))
            {
                return "Engineer";
            }

            return "User";
        }
    }
}
