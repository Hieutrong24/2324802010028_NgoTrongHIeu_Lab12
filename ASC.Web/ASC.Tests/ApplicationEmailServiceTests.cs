using ASC.Model;
using ASC.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;

namespace ASC.Tests
{
    public class ApplicationEmailServiceTests
    {
        [Fact]
        public async Task PromotionEmail_IsSent_WhenPromotionCreated_Test()
        {
            var emailSenderMock = new Mock<IEmailSender>();
            var service = CreateService(emailSenderMock);
            var promotion = CreatePromotion();

            await service.SendPromotionCreatedAsync(
                promotion,
                new[] { "customer@asc.com" },
                "http://localhost/promotions");

            emailSenderMock.Verify(x => x.SendEmailAsync(
                "customer@asc.com",
                "ASC - New Promotion Available",
                It.Is<string>(body =>
                    body.Contains("Spring Promo") &&
                    body.Contains("SPRING10"))), Times.Once);
        }

        [Fact]
        public async Task PromotionEmail_IsSent_WhenPromotionActivated_Test()
        {
            var emailSenderMock = new Mock<IEmailSender>();
            var service = CreateService(emailSenderMock);
            var promotion = CreatePromotion();

            await service.SendPromotionActivatedAsync(
                promotion,
                new[] { "customer@asc.com" },
                "http://localhost/promotions");

            emailSenderMock.Verify(x => x.SendEmailAsync(
                "customer@asc.com",
                "ASC - Promotion Activated",
                It.Is<string>(body =>
                    body.Contains("Spring Promo") &&
                    body.Contains("SPRING10"))), Times.Once);
        }

        [Fact]
        public async Task ServiceRequestEmail_IsSent_WhenStatusChanged_Test()
        {
            var emailSenderMock = new Mock<IEmailSender>();
            var service = CreateService(emailSenderMock);
            var serviceRequest = new ServiceRequest
            {
                Id = "SR-001",
                CustomerEmail = "customer@asc.com",
                VehicleName = "Honda City",
                VehicleType = "Car",
                RequestedDate = new DateTime(2026, 5, 15),
                Status = "Completed"
            };

            await service.SendServiceRequestStatusChangedAsync(
                serviceRequest,
                "InProgress",
                "http://localhost/dashboard");

            emailSenderMock.Verify(x => x.SendEmailAsync(
                "customer@asc.com",
                "ASC - Service Request Status: Completed",
                It.Is<string>(body =>
                    body.Contains("SR-001") &&
                    body.Contains("Honda City") &&
                    body.Contains("Completed"))), Times.Once);
        }

        [Fact]
        public async Task AccountManagementEmail_IsSent_WhenCustomerStatusChanged_Test()
        {
            var emailSenderMock = new Mock<IEmailSender>();
            var service = CreateService(emailSenderMock);
            var user = new IdentityUser
            {
                Email = "customer@asc.com",
                UserName = "customer@asc.com"
            };

            await service.SendCustomerStatusChangedAsync(
                user,
                false,
                "http://localhost/login");

            emailSenderMock.Verify(x => x.SendEmailAsync(
                "customer@asc.com",
                "ASC - Customer Account Status Updated",
                It.Is<string>(body =>
                    body.Contains("customer@asc.com") &&
                    body.Contains("Deactive"))), Times.Once);
        }

        private static ApplicationEmailService CreateService(Mock<IEmailSender> emailSenderMock)
        {
            var loggerMock = new Mock<ILogger<ApplicationEmailService>>();

            return new ApplicationEmailService(
                emailSenderMock.Object,
                loggerMock.Object);
        }

        private static Promotion CreatePromotion()
        {
            return new Promotion
            {
                Title = "Spring Promo",
                PromotionCode = "SPRING10",
                Description = "Discount for spring services",
                StartDate = new DateTime(2026, 5, 1),
                EndDate = new DateTime(2026, 5, 31),
                IsActive = true
            };
        }
    }
}
