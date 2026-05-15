using ASC.Business.Interfaces;
using ASC.Model;
using ASC.Web.Areas.Promotions.Models;
using ASC.Web.Controllers;
using ASC.Web.Hubs;
using ASC.Web.Services;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace ASC.Web.Areas.Promotions.Controllers
{
    [Area("Promotions")]
    public class PromotionController : BaseController
    {
        private readonly IPromotionOperations _promotionOperations;
        private readonly IMapper _mapper;
        private readonly IHubContext<PromotionHub> _promotionHubContext;
        private readonly IApplicationEmailService _emailService;
        private readonly UserManager<IdentityUser> _userManager;

        public PromotionController(
            IPromotionOperations promotionOperations,
            IMapper mapper,
            IHubContext<PromotionHub> promotionHubContext,
            IApplicationEmailService emailService,
            UserManager<IdentityUser> userManager)
        {
            _promotionOperations = promotionOperations;
            _mapper = mapper;
            _promotionHubContext = promotionHubContext;
            _emailService = emailService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var promotions = await _promotionOperations.GetActivePromotionsAsync();

            var model = new PromotionsViewModel
            {
                Promotions = _mapper.Map<List<PromotionViewModel>>(promotions)
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var promotion = await _promotionOperations.GetPromotionByIdAsync(string.Empty, id);

            if (promotion == null)
            {
                return NotFound();
            }

            return View(_mapper.Map<PromotionViewModel>(promotion));
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            var promotions = await _promotionOperations.GetAllPromotionsAsync();

            var model = new PromotionsViewModel
            {
                Promotions = _mapper.Map<List<PromotionViewModel>>(promotions)
            };

            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new PromotionViewModel());
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PromotionViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var promotion = _mapper.Map<Promotion>(model);
            promotion.CreatedBy = User.Identity?.Name;

            await _promotionOperations.CreatePromotionAsync(promotion);

            await PublishPromotionAsync("PromotionCreated", promotion);
            await NotifyCustomersPromotionCreatedAsync(promotion);

            TempData["SuccessMessage"] = "Promotion created successfully.";

            return RedirectToAction(nameof(Manage));
        }

        private async Task PublishPromotionAsync(string eventName, Promotion promotion)
        {
            await _promotionHubContext.Clients.All.SendAsync(
                eventName,
                new
                {
                    promotion.Title,
                    promotion.PromotionCode,
                    promotion.Description,
                    promotion.StartDate,
                    promotion.EndDate
                });
        }

        private async Task NotifyCustomersPromotionCreatedAsync(Promotion promotion)
        {
            var customers = await _userManager.GetUsersInRoleAsync("User");
            var customerEmails = customers
                .Where(x => !(x.LockoutEnd.HasValue && x.LockoutEnd.Value > DateTimeOffset.UtcNow))
                .Select(x => x.Email ?? string.Empty);

            await _emailService.SendPromotionCreatedAsync(
                promotion,
                customerEmails,
                GetPromotionsUrl());
        }

        private string GetPromotionsUrl()
        {
            return Url.Action(
                "Index",
                "Promotion",
                new { area = "Promotions" },
                Request.Scheme) ?? "/";
        }
    }
}
