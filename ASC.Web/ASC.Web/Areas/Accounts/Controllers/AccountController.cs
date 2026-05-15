using ASC.Web.Areas.Accounts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ASC.Web.Services;
namespace ASC.Web.Areas.Accounts.Controllers
{
    [Area("Accounts")]
    [Authorize]
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IApplicationEmailService _emailService;
        private readonly SignInManager<IdentityUser> _signInManager;
        public AccountController(
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IApplicationEmailService emailService,
            SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _emailService = emailService;
            _signInManager = signInManager;
        }
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> ServiceEngineers()
        {
            var model = await GetServiceEngineerViewModelAsync();
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ServiceEngineers(ServiceEngineerViewModel model)
        {
            var isUpdate = !string.IsNullOrWhiteSpace(model.ServiceEngineer.Id);

            if (!isUpdate && string.IsNullOrWhiteSpace(model.ServiceEngineer.Password))
            {
                ModelState.AddModelError("ServiceEngineer.Password", "Password is required");
            }

            if (!ModelState.IsValid)
            {
                var reloadModel = await GetServiceEngineerViewModelAsync();
                reloadModel.ServiceEngineer = model.ServiceEngineer;
                return View(reloadModel);
            }

            var existingUser = await _userManager.FindByEmailAsync(model.ServiceEngineer.Email);

            if (!isUpdate && existingUser != null)
            {
                ModelState.AddModelError("ServiceEngineer.Email", "Email is already taken");

                var reloadModel = await GetServiceEngineerViewModelAsync();
                reloadModel.ServiceEngineer = model.ServiceEngineer;
                return View(reloadModel);
            }

            if (isUpdate)
            {
                var userToUpdate = await _userManager.FindByIdAsync(model.ServiceEngineer.Id!);

                if (userToUpdate == null)
                {
                    ModelState.AddModelError(string.Empty, "Service Engineer not found.");

                    var reloadModel = await GetServiceEngineerViewModelAsync();
                    reloadModel.ServiceEngineer = model.ServiceEngineer;
                    return View(reloadModel);
                }

                var emailOwner = await _userManager.FindByEmailAsync(model.ServiceEngineer.Email);

                if (emailOwner != null && emailOwner.Id != userToUpdate.Id)
                {
                    ModelState.AddModelError("ServiceEngineer.Email", "Email is already taken by another user.");

                    var reloadModel = await GetServiceEngineerViewModelAsync();
                    reloadModel.ServiceEngineer = model.ServiceEngineer;
                    return View(reloadModel);
                }

                userToUpdate.UserName = model.ServiceEngineer.UserName;
                userToUpdate.Email = model.ServiceEngineer.Email;
                userToUpdate.EmailConfirmed = true;

                if (model.ServiceEngineer.IsActive)
                {
                    userToUpdate.LockoutEnabled = false;
                    userToUpdate.LockoutEnd = null;
                }
                else
                {
                    userToUpdate.LockoutEnabled = true;
                    userToUpdate.LockoutEnd = DateTimeOffset.MaxValue;
                }

                var updateResult = await _userManager.UpdateAsync(userToUpdate);

                if (!updateResult.Succeeded)
                {
                    foreach (var error in updateResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }

                    var reloadModel = await GetServiceEngineerViewModelAsync();
                    reloadModel.ServiceEngineer = model.ServiceEngineer;
                    return View(reloadModel);
                }

                if (!string.IsNullOrWhiteSpace(model.ServiceEngineer.Password))
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(userToUpdate);
                    var resetResult = await _userManager.ResetPasswordAsync(
                        userToUpdate,
                        token,
                        model.ServiceEngineer.Password);

                    if (!resetResult.Succeeded)
                    {
                        foreach (var error in resetResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }

                        var reloadModel = await GetServiceEngineerViewModelAsync();
                        reloadModel.ServiceEngineer = model.ServiceEngineer;
                        return View(reloadModel);
                    }
                }

                if (!await _userManager.IsInRoleAsync(userToUpdate, "Engineer"))
                {
                    await _userManager.AddToRoleAsync(userToUpdate, "Engineer");
                }

                TempData["SuccessMessage"] = "Service Engineer updated successfully.";
                await _emailService.SendServiceEngineerUpdatedAsync(
                    userToUpdate,
                    model.ServiceEngineer.IsActive,
                    GetLoginUrl());
                return RedirectToAction(nameof(ServiceEngineers));
            }



            if (string.IsNullOrWhiteSpace(model.ServiceEngineer.Password))
            {
                ModelState.AddModelError(
                    nameof(model.ServiceEngineer.Password),
                    "Password is required for a new service engineer.");

                var reloadModel = await GetServiceEngineerViewModelAsync();
                reloadModel.ServiceEngineer = model.ServiceEngineer;
                return View(reloadModel);
            }

            var user = new IdentityUser
            {
                UserName = model.ServiceEngineer.UserName,
                Email = model.ServiceEngineer.Email,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, model.ServiceEngineer.Password);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                var reloadModel = await GetServiceEngineerViewModelAsync();
                reloadModel.ServiceEngineer = model.ServiceEngineer;
                return View(reloadModel);
            }

            if (!await _roleManager.RoleExistsAsync("Engineer"))
            {
                await _roleManager.CreateAsync(new IdentityRole("Engineer"));
            }

            await _userManager.AddToRoleAsync(user, "Engineer");
            if (!model.ServiceEngineer.IsActive)
            {
                user.LockoutEnabled = true;
                user.LockoutEnd = DateTimeOffset.MaxValue;
                await _userManager.UpdateAsync(user);
            }

            await _emailService.SendServiceEngineerCreatedAsync(
                user,
                model.ServiceEngineer.IsActive,
                GetLoginUrl());

            TempData["SuccessMessage"] = "Service Engineer created successfully.";

            return RedirectToAction(nameof(ServiceEngineers));
        }

        private async Task<ServiceEngineerViewModel> GetServiceEngineerViewModelAsync()
        {
            var engineerUsers = await _userManager.GetUsersInRoleAsync("Engineer");

            return new ServiceEngineerViewModel
            {
                ServiceEngineers = engineerUsers.Select(user => new ServiceEngineerRegistrationViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    UserName = user.UserName ?? string.Empty,
                    IsActive = !(user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow)
                }).ToList()
            };
        }
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Customers()
        {
            var customerUsers = await _userManager.GetUsersInRoleAsync("User");

            var model = new CustomerViewModel
            {
                Customers = customerUsers.Select(user => new CustomerRegistrationViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    UserName = user.UserName ?? string.Empty,
                    IsActive = !(user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow)
                }).ToList()
            };

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Customers(CustomerViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Customer.Id))
            {
                ModelState.AddModelError(string.Empty, "Please select a customer to update.");

                var reloadModel = await GetCustomerViewModelAsync();
                reloadModel.Customer = model.Customer;
                return View(reloadModel);
            }

            var customer = await _userManager.FindByIdAsync(model.Customer.Id);

            if (customer == null)
            {
                ModelState.AddModelError(string.Empty, "Customer not found.");

                var reloadModel = await GetCustomerViewModelAsync();
                reloadModel.Customer = model.Customer;
                return View(reloadModel);
            }

            if (model.Customer.IsActive)
            {
                customer.LockoutEnabled = false;
                customer.LockoutEnd = null;
            }
            else
            {
                customer.LockoutEnabled = true;
                customer.LockoutEnd = DateTimeOffset.MaxValue;
            }

            var updateResult = await _userManager.UpdateAsync(customer);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                var reloadModel = await GetCustomerViewModelAsync();
                reloadModel.Customer = model.Customer;
                return View(reloadModel);
            }

            await _emailService.SendCustomerStatusChangedAsync(
                customer,
                model.Customer.IsActive,
                GetLoginUrl());

            TempData["SuccessMessage"] = "Customer updated successfully.";

            return RedirectToAction(nameof(Customers));
        }

        private async Task<CustomerViewModel> GetCustomerViewModelAsync()
        {
            var customerUsers = await _userManager.GetUsersInRoleAsync("User");

            return new CustomerViewModel
            {
                Customers = customerUsers.Select(user => new CustomerRegistrationViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    UserName = user.UserName ?? string.Empty,
                    IsActive = !(user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow)
                }).ToList()
            };
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var model = new ProfileModel
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Profile(ProfileModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var setUserNameResult = await _userManager.SetUserNameAsync(user, model.UserName);

            if (!setUserNameResult.Succeeded)
            {
                foreach (var error in setUserNameResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);

            TempData["SuccessMessage"] = "Profile updated successfully.";

            return RedirectToAction(nameof(Profile));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustomer(string customerId)
        {
            if (string.IsNullOrWhiteSpace(customerId))
            {
                TempData["ErrorMessage"] = "Invalid customer ID.";
                return RedirectToAction(nameof(Customers));
            }

            var customer = await _userManager.FindByIdAsync(customerId);

            if (customer == null)
            {
                TempData["ErrorMessage"] = "Customer not found.";
                return RedirectToAction(nameof(Customers));
            }

            var deleteResult = await _userManager.DeleteAsync(customer);

            if (!deleteResult.Succeeded)
            {
                TempData["ErrorMessage"] = "Failed to delete customer account.";
                return RedirectToAction(nameof(Customers));
            }

            TempData["SuccessMessage"] = "Customer account deleted successfully.";
            return RedirectToAction(nameof(Customers));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteServiceEngineer(string engineerId)
        {
            if (string.IsNullOrWhiteSpace(engineerId))
            {
                TempData["ErrorMessage"] = "Invalid engineer ID.";
                return RedirectToAction(nameof(ServiceEngineers));
            }

            var engineer = await _userManager.FindByIdAsync(engineerId);

            if (engineer == null)
            {
                TempData["ErrorMessage"] = "Service Engineer not found.";
                return RedirectToAction(nameof(ServiceEngineers));
            }

            var deleteResult = await _userManager.DeleteAsync(engineer);

            if (!deleteResult.Succeeded)
            {
                TempData["ErrorMessage"] = "Failed to delete service engineer account.";
                return RedirectToAction(nameof(ServiceEngineers));
            }

            TempData["SuccessMessage"] = "Service Engineer account deleted successfully.";
            return RedirectToAction(nameof(ServiceEngineers));
        }

        private string GetLoginUrl()
        {
            return Url.Page(
                "/Account/Login",
                pageHandler: null,
                values: new { area = "Identity" },
                protocol: Request.Scheme) ?? "/";
        }
    }
}
