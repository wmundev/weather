using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using weather_backend.Contracts.Requests;
using weather_backend.Models;
using weather_backend.Services.Interfaces;
using weather_domain.Entities;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public class WeatherForecastControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly CustomWebApplicationFactory<Program> _factory;

        public WeatherForecastControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        private WeatherData CreateValidWeatherData(string cityName)
        {
            return new WeatherData
            {
                Name = cityName,
                Coord = new Coordinate { Latitude = -37.8136, Longitude = 144.9631 },
                Weather = new[] { new weather_backend.Models.Weather { Id = 800, Main = "Clear", Description = "clear sky", Icon = "01n" } },
                Main = new MainWeather
                {
                    Temp = 15.0,
                    FeelsLike = 14.0,
                    TempMin = 10.0,
                    TempMax = 20.0,
                    Pressure = 1013,
                    Humidity = 70
                },
                Visibility = 10000,
                Wind = new Wind { Speed = 5.0, Degrees = 180 },
                Clouds = new Cloud { All = 0 },
                Sys = new WeatherSystem
                {
                    Type = 1,
                    Id = 1234,
                    Country = "AU",
                    Sunrise = 1613850973,
                    Sunset = 1613898712
                },
                Dt = 1613905075,
                Timezone = 39600,
                Id = 7839805,
                Cod = 200
            };
        }

        [Fact]
        public async Task GetCurrentWeatherDataById_WhenRetrieved_ShouldReturnOk()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();
            var expectedWeather = CreateValidWeatherData("Melbourne");
            mockWeather.GetCurrentWeatherDataByCityId(weather_backend.Constants.DEFAULT_CITY_ID, Arg.Any<CancellationToken>()).Returns(expectedWeather);

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather");

            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadFromJsonAsync<WeatherData>();
            Assert.Equal("Melbourne", content?.Name);
            await mockWeather.Received(1).GetCurrentWeatherDataByCityId(weather_backend.Constants.DEFAULT_CITY_ID, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetWeatherByCoordinates_WhenRetrieved_ShouldReturnOk()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();
            var expectedWeather = CreateValidWeatherData("Coordinates City");

            mockWeather.GetCurrentWeatherDataByCoordinates(Arg.Any<CoordinatesWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(expectedWeather);

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/coordinates?latitude=10.0&longitude=20.0");

            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadFromJsonAsync<WeatherData>();
            Assert.Equal("Coordinates City", content?.Name);
        }

        [Fact]
        public async Task GetWeatherByCityName_WhenRetrieved_ShouldReturnOk()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();
            var expectedWeather = CreateValidWeatherData("London");

            mockWeather.GetCurrentWeatherDataByCityName(Arg.Any<CityNameWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(expectedWeather);

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/city?cityName=London");

            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadFromJsonAsync<WeatherData>();
            Assert.Equal("London", content?.Name);
        }

        [Fact]
        public async Task GetWeatherByCityId_WhenRetrieved_ShouldReturnOk()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();
            var expectedWeather = CreateValidWeatherData("CityById");

            mockWeather.GetCurrentWeatherDataByCityId(Arg.Any<CityIdWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(expectedWeather);

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/city/12345");

            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadFromJsonAsync<WeatherData>();
            Assert.Equal("CityById", content?.Name);
        }

        [Theory]
        [InlineData("1.5")]
        [InlineData("melbourne")]
        public async Task GetWeatherByCityId_WhenTheIdIsNotAnInteger_ShouldReturn404WithoutCallingUpstream(string cityId)
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();
            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync($"/weather/city/{cityId}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            await mockWeather.DidNotReceiveWithAnyArgs().GetCurrentWeatherDataByCityId(default(CityIdWeatherRequestDto)!, default);
        }

        [Fact]
        public async Task GetWeatherByZipCode_WhenRetrieved_ShouldReturnOk()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();
            var expectedWeather = CreateValidWeatherData("Zip City");

            mockWeather.GetCurrentWeatherDataByZipCode(Arg.Any<ZipCodeWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(expectedWeather);

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/zip?zipCode=90210");

            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadFromJsonAsync<WeatherData>();
            Assert.Equal("Zip City", content?.Name);
        }

        [Fact]
        public async Task GetWeatherByCityName_WhenUpstreamReturns404_ShouldReturnProblemDetails()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();

            mockWeather.GetCurrentWeatherDataByCityName(Arg.Any<CityNameWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<WeatherData>(new HttpRequestException("upstream 404 text", null, HttpStatusCode.NotFound)));

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/city?cityName=Atlantis");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            var problem = JsonSerializer.Deserialize<ProblemDetails>(body, Constants.CamelCaseJsonOptions);
            Assert.NotNull(problem);
            Assert.Equal(404, problem.Status);
            Assert.Equal("Weather data not found.", problem.Title);
            Assert.Equal("Weather data not found for city: Atlantis", problem.Detail);
            // The old anonymous { message } shape is gone, and the exception text never leaks.
            Assert.False(problem.Extensions.ContainsKey("message"));
            Assert.DoesNotContain("upstream 404 text", body);
        }

        [Fact]
        public async Task GetWeatherByCoordinates_WhenUpstreamReturns404_ShouldReturn404()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();

            // The shape EnsureSuccessStatusCode throws: the upstream status travels on the exception.
            mockWeather.GetCurrentWeatherDataByCoordinates(Arg.Any<CoordinatesWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<WeatherData>(new HttpRequestException("Not Found", null, HttpStatusCode.NotFound)));

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/coordinates?latitude=0&longitude=0");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetWeatherByCoordinates_WhenUpstreamRejectsQuery_ShouldReturn400()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();

            mockWeather.GetCurrentWeatherDataByCoordinates(Arg.Any<CoordinatesWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<WeatherData>(new HttpRequestException("Bad Request", null, HttpStatusCode.BadRequest)));

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/coordinates?latitude=0&longitude=0");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Constants.CamelCaseJsonOptions);
            Assert.Equal("Invalid weather query.", problem!.Title);
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.InternalServerError)]
        public async Task GetWeatherByCityName_WhenUpstreamFailsWithOtherStatus_ShouldReturn502(HttpStatusCode upstreamStatus)
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();

            // A rejected API key used to surface as "city not found"; it is our fault, not the caller's.
            mockWeather.GetCurrentWeatherDataByCityName(Arg.Any<CityNameWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<WeatherData>(new HttpRequestException("upstream said no", null, upstreamStatus)));

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/city?cityName=Melbourne");

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain("upstream said no", body);
        }

        [Fact]
        public async Task GetWeatherByZipCode_WhenUpstreamIsUnreachable_ShouldReturn502()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();

            // A connection failure carries no status code at all.
            mockWeather.GetCurrentWeatherDataByZipCode(Arg.Any<ZipCodeWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<WeatherData>(new HttpRequestException("Connection refused")));

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/zip?zipCode=94040");

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        }

        [Fact]
        public async Task GetWeatherByCityId_WhenServerFaultOccurs_ShouldReturn500WithoutExceptionText()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();

            // Previously answered 400 with this text in the body - a server misconfiguration blamed on
            // the caller, and the configuration detail handed to them.
            mockWeather.GetCurrentWeatherDataByCityId(Arg.Any<CityIdWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<WeatherData>(new InvalidOperationException("SSM parameter 'weather_secrets' has no value.")));

            // Production, because Development deliberately shows exception detail to the developer.
            var client = CreateClientWithMockService(mockWeather, Environments.Production);

            var response = await client.GetAsync("/weather/city/2158177");

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain("weather_secrets", body);
        }

        [Fact]
        public async Task GetWeatherByCoordinates_WhenUpstreamTimesOut_ShouldReturn503()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();

            // What the resilience pipeline throws once it has exhausted its retries against a slow
            // upstream. It is not an HttpRequestException, so without explicit handling it would fall
            // through to the catch-all and be reported as a 400 - blaming the caller for our outage.
            mockWeather.GetCurrentWeatherDataByCoordinates(Arg.Any<CoordinatesWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<WeatherData>(new TimeoutRejectedException()));

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/coordinates?latitude=0&longitude=0");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        [Fact]
        public async Task GetWeatherByCityName_WhenCircuitBreakerIsOpen_ShouldReturn503()
        {
            var mockWeather = Substitute.For<ICurrentWeatherData>();

            mockWeather.GetCurrentWeatherDataByCityName(Arg.Any<CityNameWeatherRequestDto>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromException<WeatherData>(new BrokenCircuitException()));

            var client = CreateClientWithMockService(mockWeather);

            var response = await client.GetAsync("/weather/city?cityName=Melbourne");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Constants.CamelCaseJsonOptions);
            Assert.Equal("Weather provider unavailable.", problem!.Title);
        }

        private HttpClient CreateClientWithMockService(ICurrentWeatherData? mockWeather = null, string? environment = null)
        {
            if (mockWeather == null) mockWeather = Substitute.For<ICurrentWeatherData>();

            return _factory.WithWebHostBuilder(builder =>
            {
                if (environment is not null)
                {
                    builder.UseEnvironment(environment);
                    // Only appsettings.Development.json names a region; without one the AWS clients the
                    // host builds at startup refuse to construct. Nothing here calls AWS.
                    builder.UseSetting("AWS:Region", "us-east-1");
                }

                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton(mockWeather);
                });
            }).CreateClient();
        }
    }
}
