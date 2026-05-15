using System.Net;
using ASC.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ASC.Web.Services
{
    public class ApplicationEmailService : IApplicationEmailService
    {
        private readonly IEmailSender _emailSender;
        private readonly ILogger<ApplicationEmailService> _logger;

        public ApplicationEmailService(
            IEmailSender emailSender,
            ILogger<ApplicationEmailService> logger)
        {
            _emailSender = emailSender;
            _logger = logger;
        }

        public Task SendAccountRegisteredAsync(string email, string confirmationUrl)
        {
            return SendSingleAsync(
                email,
                "ASC - Confirm your email",
                $"""
                <h2>Welcome to Automobile Service Center</h2>
                <p>Your ASC account has been registered.</p>
                <p><a href="{EncodeAttribute(confirmationUrl)}">Confirm your email</a></p>
                """);
        }

        public Task SendPasswordResetLinkAsync(string email, string resetUrl)
        {
            return SendSingleAsync(
                email,
                "ASC - Reset your password",
                $"""
                <h2>Password reset request</h2>
                <p>Use the link below to reset your ASC password.</p>
                <p><a href="{EncodeAttribute(resetUrl)}">Reset password</a></p>
                """);
        }

        public Task SendPasswordResetCompletedAsync(string email, string loginUrl)
        {
            return SendSingleAsync(
                email,
                "ASC - Password reset completed",
                $"""
                <h2>Password updated</h2>
                <p>Your ASC password has been reset successfully.</p>
                <p><a href="{EncodeAttribute(loginUrl)}">Go to ASC login</a></p>
                """);
        }

        public Task SendServiceEngineerCreatedAsync(IdentityUser user, bool isActive, string loginUrl)
        {
            return SendSingleAsync(
                user.Email,
                "ASC - Service Engineer Account Created",
                $"""
                <h2>Service engineer account created</h2>
                <p>Your service engineer account has been created.</p>
                <ul>
                    <li>Email: {Encode(user.Email)}</li>
                    <li>Username: {Encode(user.UserName)}</li>
                    <li>Status: {GetStatusText(isActive)}</li>
                </ul>
                <p><a href="{EncodeAttribute(loginUrl)}">Open ASC</a></p>
                """);
        }

        public Task SendServiceEngineerUpdatedAsync(IdentityUser user, bool isActive, string loginUrl)
        {
            return SendSingleAsync(
                user.Email,
                "ASC - Service Engineer Account Updated",
                $"""
                <h2>Service engineer account updated</h2>
                <p>Your service engineer account information has been updated.</p>
                <ul>
                    <li>Email: {Encode(user.Email)}</li>
                    <li>Username: {Encode(user.UserName)}</li>
                    <li>Status: {GetStatusText(isActive)}</li>
                </ul>
                <p><a href="{EncodeAttribute(loginUrl)}">Open ASC</a></p>
                """);
        }

        public Task SendCustomerStatusChangedAsync(IdentityUser user, bool isActive, string loginUrl)
        {
            return SendSingleAsync(
                user.Email,
                "ASC - Customer Account Status Updated",
                $"""
                <h2>Customer account status updated</h2>
                <p>Your ASC customer account status has changed.</p>
                <ul>
                    <li>Email: {Encode(user.Email)}</li>
                    <li>Status: {GetStatusText(isActive)}</li>
                </ul>
                <p><a href="{EncodeAttribute(loginUrl)}">Open ASC</a></p>
                """);
        }

        public Task SendServiceRequestCreatedAsync(ServiceRequest serviceRequest, string requestUrl)
        {
            return SendSingleAsync(
                serviceRequest.CustomerEmail,
                "ASC - Service Request Created",
                BuildServiceRequestBody(
                    "Service request created",
                    serviceRequest,
                    requestUrl));
        }

        public Task SendServiceRequestStatusChangedAsync(ServiceRequest serviceRequest, string previousStatus, string requestUrl)
        {
            return SendSingleAsync(
                serviceRequest.CustomerEmail,
                $"ASC - Service Request Status: {serviceRequest.Status}",
                BuildServiceRequestBody(
                    $"Service request status changed from {Encode(previousStatus)} to {Encode(serviceRequest.Status)}",
                    serviceRequest,
                    requestUrl));
        }

        public Task SendPromotionCreatedAsync(Promotion promotion, IEnumerable<string> customerEmails, string promotionsUrl)
        {
            return SendPromotionAsync(
                customerEmails,
                "ASC - New Promotion Available",
                "New promotion available",
                promotion,
                promotionsUrl);
        }

        public Task SendPromotionUpdatedAsync(Promotion promotion, IEnumerable<string> customerEmails, string promotionsUrl)
        {
            return SendPromotionAsync(
                customerEmails,
                "ASC - Promotion Updated",
                "Promotion updated",
                promotion,
                promotionsUrl);
        }

        public Task SendPromotionActivatedAsync(Promotion promotion, IEnumerable<string> customerEmails, string promotionsUrl)
        {
            return SendPromotionAsync(
                customerEmails,
                "ASC - Promotion Activated",
                "Promotion activated",
                promotion,
                promotionsUrl);
        }

        public Task SendPromotionDeactivatedAsync(Promotion promotion, IEnumerable<string> customerEmails, string promotionsUrl)
        {
            return SendPromotionAsync(
                customerEmails,
                "ASC - Promotion Deactivated",
                "Promotion deactivated",
                promotion,
                promotionsUrl);
        }

        private async Task SendPromotionAsync(
            IEnumerable<string> customerEmails,
            string subject,
            string heading,
            Promotion promotion,
            string promotionsUrl)
        {
            var body = $"""
                <h2>{Encode(heading)}</h2>
                <ul>
                    <li>Title: {Encode(promotion.Title)}</li>
                    <li>Promotion Code: {Encode(string.IsNullOrWhiteSpace(promotion.PromotionCode) ? "-" : promotion.PromotionCode)}</li>
                    <li>Description: {Encode(promotion.Description)}</li>
                    <li>Start Date: {promotion.StartDate:dd/MM/yyyy}</li>
                    <li>End Date: {promotion.EndDate:dd/MM/yyyy}</li>
                </ul>
                <p><a href="{EncodeAttribute(promotionsUrl)}">View promotions</a></p>
                """;

            await SendManyAsync(customerEmails, subject, body);
        }

        private static string BuildServiceRequestBody(
            string heading,
            ServiceRequest serviceRequest,
            string requestUrl)
        {
            return $"""
                <h2>{heading}</h2>
                <ul>
                    <li>ServiceRequestID: {Encode(serviceRequest.Id)}</li>
                    <li>VehicleName: {Encode(serviceRequest.VehicleName)}</li>
                    <li>VehicleType: {Encode(serviceRequest.VehicleType)}</li>
                    <li>RequestedDate: {serviceRequest.RequestedDate:dd/MM/yyyy}</li>
                    <li>Status: {Encode(serviceRequest.Status)}</li>
                </ul>
                <p><a href="{EncodeAttribute(requestUrl)}">Open ASC dashboard</a></p>
                """;
        }

        private async Task SendManyAsync(
            IEnumerable<string> emails,
            string subject,
            string body)
        {
            var distinctEmails = emails
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var email in distinctEmails)
            {
                await SendSingleAsync(email, subject, body);
            }
        }

        private async Task SendSingleAsync(
            string? email,
            string subject,
            string body)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                _logger.LogWarning("Email skipped because recipient is empty. Subject: {Subject}", subject);
                return;
            }

            await _emailSender.SendEmailAsync(email, subject, body);
            _logger.LogInformation("Application email processed. Recipient: {Recipient}, Subject: {Subject}", email, subject);
        }

        private static string GetStatusText(bool isActive)
        {
            return isActive ? "Active" : "Deactive";
        }

        private static string Encode(string? value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }

        private static string EncodeAttribute(string? value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }
    }
}
