using ASC.Business.Interfaces;
using ASC.Business.Operations;
using ASC.DataAccess.Repository;
using ASC.Model;
using ASC.Web.Areas.Promotions.Controllers;
using ASC.Web.Areas.Promotions.Models;
using ASC.Web.Hubs;
using ASC.Web.Services;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace ASC.Tests
{
    public class PromotionTests
    {
        [Fact]
        public async Task PromotionController_Index_ReturnsView_Test()
        {
            var controller = CreateController();

            var result = await controller.Index();

            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task PromotionController_Manage_Admin_ReturnsView_Test()
        {
            var controller = CreateController();

            var result = await controller.Manage();

            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task PromotionController_Create_InvalidModel_ReturnsView_Test()
        {
            var controller = CreateController();
            controller.ModelState.AddModelError("Title", "Title is required.");

            var result = await controller.Create(new PromotionViewModel());

            Assert.IsType<ViewResult>(result);
        }

        [Fact]
        public async Task PromotionOperations_GetActivePromotions_ReturnsOnlyActiveAndValidPromotions_Test()
        {
            var now = DateTime.Now;
            var promotions = new List<Promotion>
            {
                new Promotion
                {
                    Title = "Active",
                    Description = "Active promotion",
                    IsActive = true,
                    StartDate = now.AddDays(-1),
                    EndDate = now.AddDays(1)
                },
                new Promotion
                {
                    Title = "Inactive",
                    Description = "Inactive promotion",
                    IsActive = false,
                    StartDate = now.AddDays(-1),
                    EndDate = now.AddDays(1)
                },
                new Promotion
                {
                    Title = "Expired",
                    Description = "Expired promotion",
                    IsActive = true,
                    StartDate = now.AddDays(-10),
                    EndDate = now.AddDays(-1)
                }
            };

            var repositoryMock = new Mock<IRepository<Promotion>>();
            repositoryMock.Setup(x => x.GetAll()).Returns(promotions.AsQueryable());

            var unitOfWorkMock = new Mock<IUnitOfWork>();
            unitOfWorkMock
                .Setup(x => x.PromotionRepository)
                .Returns(repositoryMock.Object);

            var operations = new PromotionOperations(unitOfWorkMock.Object);

            var result = await operations.GetActivePromotionsAsync();

            Assert.Single(result);
            Assert.Equal("Active", result[0].Title);
        }

        private static PromotionController CreateController()
        {
            var operationsMock = new Mock<IPromotionOperations>();
            operationsMock
                .Setup(x => x.GetActivePromotionsAsync())
                .ReturnsAsync(new List<Promotion>());
            operationsMock
                .Setup(x => x.GetAllPromotionsAsync())
                .ReturnsAsync(new List<Promotion>());

            var mapperConfig = new MapperConfiguration(cfg =>
            {
                cfg.AddProfile<PromotionMappingProfile>();
            });

            var hubContextMock = new Mock<IHubContext<PromotionHub>>();
            var emailServiceMock = new Mock<IApplicationEmailService>();

            return new PromotionController(
                operationsMock.Object,
                mapperConfig.CreateMapper(),
                hubContextMock.Object,
                emailServiceMock.Object,
                CreateUserManagerMock().Object);
        }

        private static Mock<UserManager<IdentityUser>> CreateUserManagerMock()
        {
            var storeMock = new Mock<IUserStore<IdentityUser>>();
            var optionsMock = new Mock<IOptions<IdentityOptions>>();
            var passwordHasherMock = new Mock<IPasswordHasher<IdentityUser>>();
            var userValidators = new List<IUserValidator<IdentityUser>>();
            var passwordValidators = new List<IPasswordValidator<IdentityUser>>();
            var normalizerMock = new Mock<ILookupNormalizer>();
            var errorDescriber = new IdentityErrorDescriber();
            var serviceProviderMock = new Mock<IServiceProvider>();
            var loggerMock = new Mock<ILogger<UserManager<IdentityUser>>>();

            return new Mock<UserManager<IdentityUser>>(
                storeMock.Object,
                optionsMock.Object,
                passwordHasherMock.Object,
                userValidators,
                passwordValidators,
                normalizerMock.Object,
                errorDescriber,
                serviceProviderMock.Object,
                loggerMock.Object);
        }
    }
}
