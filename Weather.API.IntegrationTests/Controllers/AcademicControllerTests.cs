using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using weather_backend.Contracts.Responses;
using weather_backend.Models;
using weather_backend.Services.Interfaces;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public class AcademicControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly CustomWebApplicationFactory<Program> _factory;

        public AcademicControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task GetAcademicById_WhenTheAcademicExists_ShouldReturnAcademicInfo()
        {
            // Arrange
            var mockService = Substitute.For<IAcademicService>();
            var expectedAcademic = new Academic
            {
                ACNUM = 100,
                DEPTNUM = 10,
                FAMNAME = "Doe",
                GIVENAME = "John",
                INITIALS = "J.D.",
                TITLE = "Dr."
            };

            mockService.GetAcademicByIdAsync(100, Arg.Any<CancellationToken>()).Returns(expectedAcademic);

            var client = CreateClientWithMockService(mockService);

            // Act
            var response = await client.GetAsync("/academic?id=100");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadFromJsonAsync<AcademicResponse>();

            Assert.NotNull(content);
            Assert.Equal(expectedAcademic.ACNUM, content.AcademicNumber);
            Assert.Equal(expectedAcademic.DEPTNUM, content.DepartmentNumber);
            Assert.Equal(expectedAcademic.FAMNAME, content.FamilyName);
            Assert.Equal(expectedAcademic.GIVENAME, content.GivenName);
            Assert.Equal(expectedAcademic.INITIALS, content.Initials);
            Assert.Equal(expectedAcademic.TITLE, content.Title);
        }

        [Fact]
        public async Task GetAcademicById_WhenTheAcademicExists_ShouldUseCamelCasePropertyNames()
        {
            var mockService = Substitute.For<IAcademicService>();
            mockService.GetAcademicByIdAsync(100, Arg.Any<CancellationToken>())
                .Returns(new Academic { ACNUM = 100, DEPTNUM = 10, FAMNAME = "Doe", GIVENAME = "John", INITIALS = "J.D.", TITLE = "Dr." });
            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync("/academic?id=100");

            response.EnsureSuccessStatusCode();
            // The table's column names (ACNUM, FAMNAME, ...) must not leak onto the wire.
            Assert.Equal(
                "{\"academicNumber\":100,\"departmentNumber\":10,\"familyName\":\"Doe\",\"givenName\":\"John\",\"initials\":\"J.D.\",\"title\":\"Dr.\"}",
                await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task GetAcademicById_WhenTheAcademicDoesNotExist_ShouldReturn404()
        {
            // Arrange
            var mockService = Substitute.For<IAcademicService>();
            mockService.GetAcademicByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns((Academic?)null);

            var client = CreateClientWithMockService(mockService);

            // Act
            var response = await client.GetAsync("/academic?id=999999");

            // Assert: the service used to call First() on an empty result, which surfaced as a 500.
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetAcademicById_WhenTheDatabaseIsNotConfigured_ShouldReturn503()
        {
            // Registration reads the connection string eagerly, before a test host's configuration overrides
            // apply, so remove the service outright: that is the state an unset connection string produces.
            var client = _factory.WithWebHostBuilder(builder =>
                    builder.ConfigureTestServices(services => services.RemoveAll<IAcademicService>()))
                .CreateClient();

            var response = await client.GetAsync("/academic?id=1");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        [Fact]
        public async Task GetAcademicById_WhenTheIdIsMissing_ShouldReturn400()
        {
            var mockService = Substitute.For<IAcademicService>();
            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync("/academic");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            await mockService.DidNotReceiveWithAnyArgs().GetAcademicByIdAsync(default, default);
        }

        private HttpClient CreateClientWithMockService(IAcademicService? mockService = null)
        {
            if (mockService == null)
            {
                mockService = Substitute.For<IAcademicService>();
            }

            return _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton(mockService);
                });
            }).CreateClient();
        }
    }
}
