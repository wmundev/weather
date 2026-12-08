using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using weather_backend.Contracts.Requests;
using weather_backend.Models;
using weather_backend.Services.Interfaces;
using weather_domain.Entities;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public class RateLimitingTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        // Any cheap route with no external dependency will do; it only has to reach the pipeline.
        private const string CheapRoute = "/api/stringbase64/encodebase64?stringToEncode=hello";

        private readonly CustomWebApplicationFactory<Program> _factory;

        public RateLimitingTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        /// <summary>
        /// Each test gets its own host, and therefore its own limiter state, with limits low enough that
        /// the boundary is reached in a handful of requests rather than a hundred.
        /// </summary>
        private HttpClient CreateClientWithLimits(Dictionary<string, string?> limits,
            ICurrentWeatherData? mockWeather = null)
        {
            return _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(limits));

                if (mockWeather is not null)
                {
                    builder.ConfigureTestServices(services => services.AddSingleton(mockWeather));
                }
            }).CreateClient();
        }

        private static WeatherData CreateValidWeatherData(string cityName)
        {
            return new WeatherData
            {
                Name = cityName,
                Coord = new Coordinate { Latitude = -37.8136, Longitude = 144.9631 },
                Weather = new[] { new weather_backend.Models.Weather { Id = 800, Main = "Clear", Description = "clear sky", Icon = "01n" } },
                Main = new MainWeather { Temp = 15.0, FeelsLike = 14.0, TempMin = 10.0, TempMax = 20.0, Pressure = 1013, Humidity = 70 },
                Visibility = 10000,
                Wind = new Wind { Speed = 5.0, Degrees = 180 },
                Clouds = new Cloud { All = 0 },
                Sys = new WeatherSystem { Type = 1, Id = 1234, Country = "AU", Sunrise = 1613850973, Sunset = 1613898712 },
                Dt = 1613905075,
                Timezone = 39600,
                Id = 7839805,
                Cod = 200
            };
        }

        [Fact]
        public async Task Endpoint_WhenWithinTheLimit_ShouldNotThrottle()
        {
            var client = CreateClientWithLimits(new Dictionary<string, string?>
            {
                ["RateLimiting:PermitLimit"] = "3",
                ["RateLimiting:WindowSeconds"] = "60"
            });

            for (var i = 0; i < 3; i++)
            {
                var response = await client.GetAsync(CheapRoute);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
        }

        [Fact]
        public async Task Endpoint_WhenLimitExceeded_ShouldReturn429WithRetryAfterAndProblemDetails()
        {
            var client = CreateClientWithLimits(new Dictionary<string, string?>
            {
                ["RateLimiting:PermitLimit"] = "2",
                ["RateLimiting:WindowSeconds"] = "60"
            });

            await client.GetAsync(CheapRoute);
            await client.GetAsync(CheapRoute);

            var throttled = await client.GetAsync(CheapRoute);

            Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);

            // Without Retry-After a caller has no way to back off correctly and will usually just spin.
            Assert.True(throttled.Headers.TryGetValues("Retry-After", out var retryAfter));
            Assert.NotEmpty(retryAfter!);

            var problem = await throttled.Content.ReadFromJsonAsync<ProblemDetails>(Constants.CamelCaseJsonOptions);
            Assert.Equal("Too many requests.", problem!.Title);
            Assert.Equal(429, problem.Status);
        }

        [Fact]
        public async Task HealthCheck_WhenLimitIsExhausted_ShouldStayExempt()
        {
            // The load balancer polls /health from a single address far more often than any caller hits
            // the API. If the limiter throttled it, healthy tasks would be pulled out of service under
            // exactly the load the limiter exists to survive.
            var client = CreateClientWithLimits(new Dictionary<string, string?>
            {
                ["RateLimiting:PermitLimit"] = "1",
                ["RateLimiting:WindowSeconds"] = "60"
            });

            for (var i = 0; i < 5; i++)
            {
                var response = await client.GetAsync("/health");
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
        }

        [Fact]
        public async Task UncachedWeatherEndpoint_WhenItsOwnLimitIsExceeded_ShouldThrottleAheadOfTheGlobalLimit()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();
            mockWeather.GetCurrentWeatherDataByCityId(Arg.Any<long>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(CreateValidWeatherData("Melbourne")));

            // Global limit stays generous: this proves the stricter per-endpoint policy is what bites,
            // not the global one.
            var client = CreateClientWithLimits(new Dictionary<string, string?>
            {
                ["RateLimiting:PermitLimit"] = "100",
                ["RateLimiting:WindowSeconds"] = "60",
                ["RateLimiting:UncachedPermitLimit"] = "1",
                ["RateLimiting:UncachedWindowSeconds"] = "60"
            }, mockWeather);

            var first = await client.GetAsync("/weather");
            var second = await client.GetAsync("/weather");

            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        }

        [Fact]
        public async Task CachedWeatherEndpoint_WhenCalledPastTheUncachedLimit_ShouldNotInheritTheUncachedPolicy()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();
            mockWeather.GetCurrentWeatherDataByCityName(Arg.Any<CityNameWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(CreateValidWeatherData("Melbourne")));

            var client = CreateClientWithLimits(new Dictionary<string, string?>
            {
                ["RateLimiting:PermitLimit"] = "100",
                ["RateLimiting:WindowSeconds"] = "60",
                ["RateLimiting:UncachedPermitLimit"] = "1",
                ["RateLimiting:UncachedWindowSeconds"] = "60"
            }, mockWeather);

            var first = await client.GetAsync("/weather/city?cityName=Melbourne");
            var second = await client.GetAsync("/weather/city?cityName=Melbourne");

            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        }
    }
}
