using ASC.Utilities;
using ASC.Web.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ASC.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ExternalLoginModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IUserStore<IdentityUser> _userStore;
        private readonly ILogger<ExternalLoginModel> _logger;

        public ExternalLoginModel(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IUserStore<IdentityUser> userStore,
            ILogger<ExternalLoginModel> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _userStore = userStore;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public string ProviderDisplayName { get; set; } = string.Empty;

        public string ReturnUrl { get; set; } = string.Empty;

        [TempData]
        public string ErrorMessage { get; set; } = string.Empty;

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;
        }

        public IActionResult OnGet()
        {
            return RedirectToPage("./Login");
        }

        public IActionResult OnPost(string provider, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(provider))
            {
                ErrorMessage = "Không tìm thấy nhà cung cấp đăng nhập.";
                return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
            }

            var redirectUrl = Url.Page(
                "./ExternalLogin",
                pageHandler: "Callback",
                values: new { returnUrl });

            var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);

            return new ChallengeResult(provider, properties);
        }

        public async Task<IActionResult> OnGetCallbackAsync(string? returnUrl = null, string? remoteError = null)
        {
            returnUrl ??= "/ServiceRequests/Dashboard/Dashboard";

            if (remoteError != null)
            {
                ErrorMessage = $"Error from external provider: {remoteError}";
                return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
            }

            var info = await _signInManager.GetExternalLoginInfoAsync();

            if (info == null)
            {
                ErrorMessage = "Error loading external login information.";
                return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
            }

            var signInResult = await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider,
                info.ProviderKey,
                isPersistent: false,
                bypassTwoFactor: true);

            if (signInResult.Succeeded)
            {
                var email = info.Principal.FindFirstValue(ClaimTypes.Email);

                if (!string.IsNullOrWhiteSpace(email))
                {
                    var signedInUser = await _userManager.FindByEmailAsync(email);
                    await SetCurrentUserSessionAsync(signedInUser);
                }

                _logger.LogInformation(
                    "{Name} logged in with {LoginProvider} provider.",
                    info.Principal.Identity?.Name,
                    info.LoginProvider);

                return LocalRedirect(GetDashboardReturnUrl(returnUrl));
            }

            if (signInResult.IsLockedOut)
            {
                return RedirectToPage("./Lockout");
            }

            ReturnUrl = returnUrl;
            ProviderDisplayName = info.ProviderDisplayName ?? info.LoginProvider;

            var externalEmail = info.Principal.FindFirstValue(ClaimTypes.Email);

            if (string.IsNullOrWhiteSpace(externalEmail))
            {
                ModelState.AddModelError(string.Empty, "Không lấy được email từ tài khoản Google.");
                return Page();
            }

            Input.Email = externalEmail;

            var existingUser = await _userManager.FindByEmailAsync(externalEmail);

            /*
             * BẢN SỬA:
             * Nếu email Google đã tồn tại trong database, kể cả Admin hoặc Engineer,
             * hệ thống sẽ liên kết Google Login với tài khoản đó rồi đăng nhập luôn.
             */
            if (existingUser != null)
            {
                var linkResult = await LinkExternalLoginIfNeededAsync(existingUser, info);

                if (!linkResult.Succeeded)
                {
                    foreach (var error in linkResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }

                    return Page();
                }

                await _signInManager.SignInAsync(existingUser, isPersistent: false, info.LoginProvider);
                await SetCurrentUserSessionAsync(existingUser);

                _logger.LogInformation(
                    "Existing user {Email} logged in with {LoginProvider} provider.",
                    existingUser.Email,
                    info.LoginProvider);

                return LocalRedirect(GetDashboardReturnUrl(returnUrl));
            }

            /*
             * Nếu email chưa tồn tại thì hiển thị form xác nhận để tạo tài khoản User mới.
             */
            return Page();
        }

        public async Task<IActionResult> OnPostConfirmationAsync(string? returnUrl = null)
        {
            returnUrl ??= "/ServiceRequests/Dashboard/Dashboard";

            var info = await _signInManager.GetExternalLoginInfoAsync();

            if (info == null)
            {
                ErrorMessage = "Error loading external login information during confirmation.";
                return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
            }

            ProviderDisplayName = info.ProviderDisplayName ?? info.LoginProvider;
            ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var existingUser = await _userManager.FindByEmailAsync(Input.Email);

            /*
             * BẢN SỬA:
             * Nếu email đã tồn tại thì không báo lỗi nữa.
             * Liên kết Google Login vào tài khoản hiện có và đăng nhập luôn.
             * Role hiện tại của tài khoản vẫn được giữ nguyên: Admin, Engineer, User...
             */
            if (existingUser != null)
            {
                var linkResult = await LinkExternalLoginIfNeededAsync(existingUser, info);

                if (!linkResult.Succeeded)
                {
                    foreach (var error in linkResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }

                    return Page();
                }

                await _signInManager.SignInAsync(existingUser, isPersistent: false, info.LoginProvider);
                await SetCurrentUserSessionAsync(existingUser);

                _logger.LogInformation(
                    "Existing user {Email} confirmed and logged in with {LoginProvider} provider.",
                    existingUser.Email,
                    info.LoginProvider);

                return LocalRedirect(GetDashboardReturnUrl(returnUrl));
            }

            /*
             * Nếu email chưa tồn tại thì tạo tài khoản mới với role User.
             */
            var user = CreateUser();

            await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);

            var emailStore = GetEmailStore();
            await emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);

            user.EmailConfirmed = true;

            var createUserResult = await _userManager.CreateAsync(user);

            if (createUserResult.Succeeded)
            {
                await EnsureRoleExistsAsync("User");
                await _userManager.AddToRoleAsync(user, "User");

                var addLoginResult = await _userManager.AddLoginAsync(user, info);

                if (addLoginResult.Succeeded)
                {
                    _logger.LogInformation(
                        "New user {Email} created an account using {LoginProvider} provider.",
                        user.Email,
                        info.LoginProvider);

                    await _signInManager.SignInAsync(user, isPersistent: false, info.LoginProvider);
                    await SetCurrentUserSessionAsync(user);

                    return LocalRedirect(GetDashboardReturnUrl(returnUrl));
                }

                foreach (var error in addLoginResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return Page();
            }

            foreach (var error in createUserResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        private async Task<IdentityResult> LinkExternalLoginIfNeededAsync(
            IdentityUser user,
            ExternalLoginInfo info)
        {
            var userLogins = await _userManager.GetLoginsAsync(user);

            var alreadyLinked = userLogins.Any(login =>
                login.LoginProvider == info.LoginProvider &&
                login.ProviderKey == info.ProviderKey);

            if (alreadyLinked)
            {
                return IdentityResult.Success;
            }

            return await _userManager.AddLoginAsync(user, info);
        }

        private IdentityUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<IdentityUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Cannot create an instance of '{nameof(IdentityUser)}'.");
            }
        }

        private IUserEmailStore<IdentityUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }

            return (IUserEmailStore<IdentityUser>)_userStore;
        }

        private async Task EnsureRoleExistsAsync(string roleName)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        private async Task SetCurrentUserSessionAsync(IdentityUser? user)
        {
            if (user == null)
            {
                return;
            }

            var roles = await _userManager.GetRolesAsync(user);

            var currentUser = new CurrentUser
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Roles = roles.ToList()
            };

            HttpContext.Session.SetSession("CurrentUser", currentUser);
        }

        private string GetDashboardReturnUrl(string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl) || returnUrl == "/")
            {
                return "/ServiceRequests/Dashboard/Dashboard";
            }

            return returnUrl;
        }
    }
}