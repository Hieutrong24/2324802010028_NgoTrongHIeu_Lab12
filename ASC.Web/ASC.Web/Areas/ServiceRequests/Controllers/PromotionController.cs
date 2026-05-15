using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASC.Web.Areas.ServiceRequests.Controllers
{
    [Area("ServiceRequests")]
    [Authorize]
    public class PromotionController : Controller
    {
        [HttpGet]
        public IActionResult Promotions()
        {
            return RedirectToAction("Index", "Promotion", new { area = "Promotions" });
        }
    }
}
