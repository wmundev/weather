using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using weather_backend.Services.Interfaces;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public sealed class GeolocationControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private const string path = "/geolocation";
        private readonly CustomWebApplicationFactory<Program> _factory;

        public GeolocationControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task GetIpAddressTest()
        {
            var mockService = Substitute.For<IGeolocationService>();
            mockService.GetIpAddress().Returns("127.0.0.1");

            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync($"{path}/ipaddress");

            response.EnsureSuccessStatusCode();
            var resultString = await response.Content.ReadAsStringAsync();
            Assert.Equal("127.0.0.1", resultString);
        }

        [Fact]
        public async Task GetLocationTest()
        {
            var mockService = Substitute.For<IGeolocationService>();
            mockService.GetLocation().Returns("Melbourne, Australia");

            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync($"{path}/location");

            response.EnsureSuccessStatusCode();
            var resultString = await response.Content.ReadAsStringAsync();
            Assert.Equal("Melbourne, Australia", resultString);
        }

        [Fact]
        public async Task GetLocation_WhenTheClientIpIsUnavailable_ReturnsBadRequest()
        {
            var mockService = Substitute.For<IGeolocationService>();
            mockService.GetLocation().Returns((string?)null);

            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync($"{path}/location");

            // The service used to call IPAddress.Parse("") here, which surfaced as a 500.
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        private HttpClient CreateClientWithMockService(IGeolocationService? mockService = null)
        {
            if (mockService == null)
            {
                mockService = Substitute.For<IGeolocationService>();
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
