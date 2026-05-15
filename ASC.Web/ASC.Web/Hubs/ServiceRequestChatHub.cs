using ASC.Business.Interfaces;
using ASC.Model;
using ASC.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ASC.Web.Hubs
{
    [Authorize]
    public class ServiceRequestChatHub : Hub
    {
        private const int MaxMessageLength = 2000;
        private readonly IChatMessageOperations _chatMessageOperations;
        private readonly IServiceNotificationOperations _notificationOperations;
        private readonly IServiceRequestAccessService _accessService;
        private readonly IServiceRequestOperations _serviceRequestOperations;

        public ServiceRequestChatHub(
            IChatMessageOperations chatMessageOperations,
            IServiceNotificationOperations notificationOperations,
            IServiceRequestAccessService accessService,
            IServiceRequestOperations serviceRequestOperations)
        {
            _chatMessageOperations = chatMessageOperations;
            _notificationOperations = notificationOperations;
            _accessService = accessService;
            _serviceRequestOperations = serviceRequestOperations;
        }

        public async Task JoinGroup(string serviceRequestId)
        {
            var serviceRequest = await GetAuthorizedServiceRequestAsync(serviceRequestId);

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                GetGroupName(serviceRequest.Id));

            var history = await _chatMessageOperations
                .GetMessagesByServiceRequestIdAsync(serviceRequest.Id);

            await Clients.Caller.SendAsync(
                "ChatHistory",
                history.Select(ToDto));
        }

        public async Task WatchGroup(string serviceRequestId)
        {
            var serviceRequest = await GetAuthorizedServiceRequestAsync(serviceRequestId);

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                GetGroupName(serviceRequest.Id));
        }

        public async Task SendMessageToGroup(string serviceRequestId, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new HubException("Message cannot be empty.");
            }

            message = message.Trim();

            if (message.Length > MaxMessageLength)
            {
                throw new HubException($"Message cannot exceed {MaxMessageLength} characters.");
            }

            var serviceRequest = await GetAuthorizedServiceRequestAsync(serviceRequestId);
            var senderEmail = await _accessService.GetCurrentUserEmailAsync(Context.User!);
            var senderUserId = await _accessService.GetCurrentUserIdAsync(Context.User!);
            var senderDisplayName = Context.User?.Identity?.Name ?? senderEmail;

            var savedMessage = await _chatMessageOperations.CreateMessageAsync(
                serviceRequest.Id,
                senderUserId,
                senderEmail,
                senderDisplayName,
                message);

            var dto = ToDto(savedMessage);
            var groupName = GetGroupName(serviceRequest.Id);

            await Clients.Group(groupName).SendAsync("ReceiveMessage", dto);
            await Clients.GroupExcept(groupName, Context.ConnectionId).SendAsync(
                "ReceiveNotification",
                new
                {
                    serviceRequestId = serviceRequest.Id,
                    title = "New chat message",
                    message = $"{senderDisplayName}: {message}",
                    sentAtUtc = savedMessage.SentAtUtc
                });

            await CreateUnreadNotificationsAsync(serviceRequest, senderEmail, message);
        }

        private async Task<ServiceRequest> GetAuthorizedServiceRequestAsync(string serviceRequestId)
        {
            if (string.IsNullOrWhiteSpace(serviceRequestId))
            {
                throw new HubException("Service request id is required.");
            }

            var serviceRequest = await _serviceRequestOperations
                .GetServiceRequestByIdAsync(serviceRequestId);

            if (serviceRequest == null || serviceRequest.IsDeleted)
            {
                throw new HubException("Service request was not found.");
            }

            var canAccess = await _accessService
                .CanAccessServiceRequestAsync(Context.User!, serviceRequest);

            if (!canAccess)
            {
                throw new HubException("You do not have access to this service request chat.");
            }

            return serviceRequest;
        }

        private async Task CreateUnreadNotificationsAsync(
            ServiceRequest serviceRequest,
            string senderEmail,
            string message)
        {
            var recipients = new[]
                {
                    serviceRequest.CustomerEmail,
                    serviceRequest.RequestedBy,
                    serviceRequest.ServiceEngineer,
                    serviceRequest.AssignedTo
                }
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(x => !x.Equals(senderEmail, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var recipient in recipients)
            {
                await _notificationOperations.CreateNotificationAsync(new ServiceNotification
                {
                    RecipientEmail = recipient,
                    Title = "New chat message",
                    Message = message,
                    NotificationType = "Chat",
                    RelatedEntityId = serviceRequest.Id,
                    RelatedEntityType = nameof(ServiceRequest),
                    IsActive = true,
                    CreatedBy = senderEmail
                });
            }
        }

        private static string GetGroupName(string serviceRequestId)
        {
            return $"service-request-chat-{serviceRequestId}";
        }

        private static object ToDto(ChatMessage message)
        {
            return new
            {
                id = message.Id,
                serviceRequestId = message.ServiceRequestId,
                senderEmail = message.SenderEmail,
                senderDisplayName = message.SenderDisplayName,
                message = message.Message,
                sentAtUtc = message.SentAtUtc
            };
        }
    }
}
