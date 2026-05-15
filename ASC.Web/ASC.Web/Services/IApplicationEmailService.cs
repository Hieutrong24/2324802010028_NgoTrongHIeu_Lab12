using ASC.Model;
using Microsoft.AspNetCore.Identity;

namespace ASC.Web.Services
{
    public interface IApplicationEmailService
    {
        Task SendAccountRegisteredAsync(string email, string confirmationUrl);

        Task SendPasswordResetLinkAsync(string email, string resetUrl);

        Task SendPasswordResetCompletedAsync(string email, string loginUrl);

        Task SendServiceEngineerCreatedAsync(IdentityUser user, bool isActive, string loginUrl);

        Task SendServiceEngineerUpdatedAsync(IdentityUser user, bool isActive, string loginUrl);

        Task SendCustomerStatusChangedAsync(IdentityUser user, bool isActive, string loginUrl);

        Task SendServiceRequestCreatedAsync(ServiceRequest serviceRequest, string requestUrl);

        Task SendServiceRequestStatusChangedAsync(ServiceRequest serviceRequest, string previousStatus, string requestUrl);

        Task SendPromotionCreatedAsync(Promotion promotion, IEnumerable<string> customerEmails, string promotionsUrl);

        Task SendPromotionUpdatedAsync(Promotion promotion, IEnumerable<string> customerEmails, string promotionsUrl);

        Task SendPromotionActivatedAsync(Promotion promotion, IEnumerable<string> customerEmails, string promotionsUrl);

        Task SendPromotionDeactivatedAsync(Promotion promotion, IEnumerable<string> customerEmails, string promotionsUrl);
    }
}
