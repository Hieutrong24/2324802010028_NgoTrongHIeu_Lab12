using ASC.Utilities;
using ASC.Web.Configuration;
using ASC.Web.Navigation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ASC.Web.ViewComponents
{
    public class LeftNavigationViewComponent : ViewComponent
    {
        private readonly INavigationCacheOperations _navigationCacheOperations;
        private readonly UserManager<IdentityUser> _userManager;

        public LeftNavigationViewComponent(
            INavigationCacheOperations navigationCacheOperations,
            UserManager<IdentityUser> userManager)
        {
            _navigationCacheOperations = navigationCacheOperations;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var currentUser = HttpContext.Session.GetSession<CurrentUser>("CurrentUser");

            var roles = currentUser?.Roles ?? new List<string>();

            if (!roles.Any() && User.Identity?.IsAuthenticated == true)
            {
                var identityUser = await _userManager.GetUserAsync(HttpContext.User);

                if (identityUser != null)
                {
                    roles = (await _userManager.GetRolesAsync(identityUser)).ToList();
                }
            }

            var menuItems = await _navigationCacheOperations.GetNavigationMenuByRolesAsync(roles);

            return View(menuItems);
        }
    }
}
