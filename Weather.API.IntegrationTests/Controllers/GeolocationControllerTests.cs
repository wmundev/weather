using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Polly.CircuitBreaker;
using Polly.Timeout;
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
        public async Task GetIpAddress_WhenCalled_ShouldReturnTheIpAddress()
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
        public async Task GetLocation_WhenTheServiceFindsALocation_ShouldReturnIt()
        {
            var mockService = Substitute.For<IGeolocationService>();
            mockService.GetLocation(Arg.Any<CancellationToken>()).Returns("Melbourne, Australia");

            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync($"{path}/location");

            response.EnsureSuccessStatusCode();
            var resultString = await response.Content.ReadAsStringAsync();
            Assert.Equal("Melbourne, Australia", resultString);
        }

        [Fact]
        public async Task GetLocation_WhenTheClientIpIsUnavailable_ShouldReturnBadRequest()
        {
            var mockService = Substitute.For<IGeolocationService>();
            mockService.GetLocation(Arg.Any<CancellationToken>()).Returns((string?)null);

            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync($"{path}/location");

            // The service used to call IPAddress.Parse("") here, which surfaced as a 500.
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Theory]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(null)]
        public async Task GetLocation_WhenTheUpstreamRequestFails_ShouldReturnBadGatewayWithoutTheExceptionText(HttpStatusCode? upstreamStatus)
        {
            const string sensitiveText = "http://ip-api.com/json/203.0.113.7 refused";
            var mockService = Substitute.For<IGeolocationService>();
            mockService.GetLocation(Arg.Any<CancellationToken>())
                .Returns(Task.FromException<string?>(new HttpRequestException(sensitiveText, null, upstreamStatus)));

            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync($"{path}/location");

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.NotNull(problem);
            Assert.Equal(502, problem.Status);
            Assert.DoesNotContain(sensitiveText, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }

        [Theory]
        // What the resilience pipeline throws for a slow upstream and for a tripped circuit breaker.
        [InlineData(typeof(TimeoutRejectedException))]
        [InlineData(typeof(BrokenCircuitException))]
        public async Task GetLocation_WhenTheResiliencePipelineGivesUp_ShouldReturnServiceUnavailable(Type failureType)
        {
            var failure = (Exception)Activator.CreateInstance(failureType)!;
            var mockService = Substitute.For<IGeolocationService>();
            mockService.GetLocation(Arg.Any<CancellationToken>()).Returns(Task.FromException<string?>(failure));

            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync($"{path}/location");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Constants.CamelCaseJsonOptions);
            Assert.NotNull(problem);
            Assert.Equal(503, problem.Status);
            Assert.Equal("Geolocation provider unavailable.", problem.Title);
        }

        [Fact]
        public async Task GetLocation_WhenCalled_ShouldPassTheRequestCancellationTokenToTheService()
        {
            var mockService = Substitute.For<IGeolocationService>();
            CancellationToken receivedToken = default;
            mockService.GetLocation(Arg.Do<CancellationToken>(token => receivedToken = token)).Returns("Melbourne, Australia");

            var client = CreateClientWithMockService(mockService);

            var response = await client.GetAsync($"{path}/location");

            response.EnsureSuccessStatusCode();
            // The action's token is HttpContext.RequestAborted, which can be cancelled; a default token cannot.
            Assert.True(receivedToken.CanBeCanceled);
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
