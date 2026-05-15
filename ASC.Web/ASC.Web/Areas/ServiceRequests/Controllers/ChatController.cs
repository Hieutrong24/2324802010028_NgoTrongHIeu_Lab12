using ASC.Business.Interfaces;
using ASC.Web.Areas.ServiceRequests.Models;
using ASC.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASC.Web.Areas.ServiceRequests.Controllers
{
    [Area("ServiceRequests")]
    [Authorize]
    public class ChatController : Controller
    {
        private readonly IServiceRequestAccessService _accessService;
        private readonly IServiceRequestOperations _serviceRequestOperations;

        public ChatController(
            IServiceRequestAccessService accessService,
            IServiceRequestOperations serviceRequestOperations)
        {
            _accessService = accessService;
            _serviceRequestOperations = serviceRequestOperations;
        }

        [HttpGet]
        public async Task<IActionResult> Room(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var serviceRequest = await _serviceRequestOperations.GetServiceRequestByIdAsync(id);

            if (serviceRequest == null || serviceRequest.IsDeleted)
            {
                return NotFound();
            }

            var canAccess = await _accessService
                .CanAccessServiceRequestAsync(User, serviceRequest);

            if (!canAccess)
            {
                return Forbid();
            }

            var model = new ChatRoomViewModel
            {
                ServiceRequestId = serviceRequest.Id,
                CustomerEmail = serviceRequest.CustomerEmail,
                VehicleName = serviceRequest.VehicleName,
                VehicleType = serviceRequest.VehicleType,
                RequestedServices = serviceRequest.RequestedServices,
                ServiceEngineer = serviceRequest.ServiceEngineer,
                Status = serviceRequest.Status,
                CurrentUserEmail = await _accessService.GetCurrentUserEmailAsync(User)
            };

            return View(model);
        }
    }
}
