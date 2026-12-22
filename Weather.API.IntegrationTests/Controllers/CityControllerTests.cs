using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using weather_backend.Contracts.Responses;
using weather_domain.Entities;
using weather_repository.City;
using weather_repository.Entities;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public class CityControllerTests(CustomWebApplicationFactory<Program> factory) : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        [Fact]
        public async Task GetCityInformation_WhenTheCityExists_ShouldReturnTheCity()
        {
            var client = CreateClientWithStoredCities();

            var response = await client.GetAsync("/city/Melbourne");

            response.EnsureSuccessStatusCode();

            var stringResponse = await response.Content.ReadAsStringAsync();
            var weatherData = JsonSerializer.Deserialize<CityResponse>(stringResponse, Constants.CamelCaseJsonOptions);

            Assert.Equal("Melbourne", weatherData?.Name);
            // The stored "coord" map must still load into the response's coordinate.
            Assert.NotEqual(0d, weatherData?.Coordinate.Latitude);
            Assert.NotEqual(0d, weatherData?.Coordinate.Longitude);
            using var json = JsonDocument.Parse(stringResponse);
            Assert.True(json.RootElement.GetProperty("coordinate").TryGetProperty("lat", out _));
            Assert.True(json.RootElement.TryGetProperty("id", out _));
        }

        [Fact]
        public async Task GetCityInformation_WhenTheCityDoesNotExist_ShouldReturn404()
        {
            var client = CreateClientWithStoredCities();

            var response = await client.GetAsync("/city/NonExistentCity");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetCityInformation_WhenTheNameCaseDiffers_ShouldReturn404()
        {
            var cityRepository = StoredCities();
            var client = CreateClientWithStoredCities(cityRepository);

            var response = await client.GetAsync("/city/melbourne");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            // The table's hash key is case-sensitive; the name must reach the lookup exactly as sent.
            await cityRepository.Received(1).GetCity("melbourne", Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetCityInformation_WhenTheNameHasSpecialCharacters_ShouldReturnTheCity()
        {
            var client = CreateClientWithStoredCities();

            var response = await client.GetAsync("/city/Khallat%20al%20Mayyah");

            response.EnsureSuccessStatusCode();

            var stringResponse = await response.Content.ReadAsStringAsync();
            var weatherData = JsonSerializer.Deserialize<CityResponse>(stringResponse, Constants.CamelCaseJsonOptions);

            Assert.Equal("Khallat al Mayyah", weatherData?.Name);
        }

        [Fact]
        public async Task GetCityInformation_WhenTheNameIsEmpty_ShouldReturn404()
        {
            var client = CreateClientWithStoredCities();

            var response = await client.GetAsync("/city/");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetCities_WhenNumIsGiven_ShouldReturnThatManyAustralianCities()
        {
            var client = CreateClientWithStoredCities();

            var response = await client.GetAsync("/city/all?num=5");

            response.EnsureSuccessStatusCode();
            var cities = await response.Content.ReadFromJsonAsync<City[]>(Constants.CamelCaseJsonOptions);
            Assert.NotNull(cities);
            Assert.Equal(5, cities.Length);
            Assert.All(cities, city => Assert.Equal("AU", city.Country));
        }

        [Fact]
        public async Task GetCities_WhenTheDatasetIsUnavailable_ShouldReturn503()
        {
            var cityRepository = StoredCities();
            cityRepository.GetAllCitiesFromJsonFile()
                .Returns(_ => throw new CityDatasetUnavailableException("/app/city.list.json", new FileNotFoundException()));
            var client = CreateClientWithStoredCities(cityRepository);

            var response = await client.GetAsync("/city/all");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("City list unavailable.", body);
            // The exception text names a path on the server.
            Assert.DoesNotContain("city.list.json", body);
        }

        [Fact]
        public async Task GetCities_WhenNumIsTooLarge_ShouldReturnBadRequest()
        {
            var client = CreateClientWithStoredCities();
            int limit = 600;

            var response = await client.GetAsync($"/city/all?num={limit}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(501)]
        public async Task GetCities_WhenNumIsOutOfRange_ShouldReturnValidationProblemDetails(int num)
        {
            var client = CreateClientWithStoredCities();

            var response = await client.GetAsync($"/city/all?num={num}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Constants.CamelCaseJsonOptions);
            Assert.NotNull(problem);
            Assert.Equal(400, problem.Status);
            Assert.True(problem.Errors.ContainsKey("num"));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(500)]
        public async Task GetCities_WhenNumIsAtABound_ShouldReturnThatMany(int num)
        {
            var client = CreateClientWithStoredCities();

            var response = await client.GetAsync($"/city/all?num={num}");

            response.EnsureSuccessStatusCode();
            var cities = await response.Content.ReadFromJsonAsync<City[]>(Constants.CamelCaseJsonOptions);
            Assert.NotNull(cities);
            Assert.Equal(num, cities.Length);
        }

        /// <summary>
        /// A repository holding the two cities these tests look up, standing in for the DynamoDB table so the
        /// lookups need no AWS credentials. Any other name is a miss, as it would be in the table.
        /// </summary>
        private static ICityRepository StoredCities()
        {
            var cityRepository = Substitute.For<ICityRepository>();
            // Every other city is Australian, with more of them than the largest num.
            cityRepository.GetAllCitiesFromJsonFile().Returns(Enumerable.Range(1, 1200).Select(id => new City
            {
                Id = id,
                Name = $"City {id}",
                State = "",
                Country = id % 2 == 0 ? "AU" : "NZ",
                Coordinate = new Coordinate { Latitude = -37, Longitude = 144 }
            }).ToArray());
            cityRepository.GetCity(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((DynamoDbCity?)null);
            cityRepository.GetCity("Melbourne", Arg.Any<CancellationToken>()).Returns(new DynamoDbCity
            {
                Id = "2158177",
                Name = "Melbourne",
                State = "",
                Country = "AU",
                Coordinate = new DynamoDbCoordinate { Latitude = -37.813999, Longitude = 144.963318 }
            });
            cityRepository.GetCity("Khallat al Mayyah", Arg.Any<CancellationToken>()).Returns(new DynamoDbCity
            {
                Id = "285787",
                Name = "Khallat al Mayyah",
                State = "",
                Country = "KW",
                Coordinate = new DynamoDbCoordinate { Latitude = 29.2, Longitude = 47.9 }
            });
            return cityRepository;
        }

        private HttpClient CreateClientWithStoredCities(ICityRepository? cityRepository = null)
        {
            cityRepository ??= StoredCities();

            return factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton(cityRepository);
                });
            }).CreateClient();
        }
    }
}
