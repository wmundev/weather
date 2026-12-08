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

        // doesn't work without json file
        // [Fact]
        // public async Task GetCities_Default_ReturnsCities()
        // {
        //     var client = factory.CreateClient();
        //
        //     var response = await client.GetAsync("/city/all");
        //
        //     response.EnsureSuccessStatusCode();
        //     var content = await response.Content.ReadAsStringAsync();
        //     var cities = JsonSerializer.Deserialize<DynamoDbCity[]>(content, Constants.CamelCaseJsonOptions); // Returns IEnumerable<City> which serializes to array
        //
        //     Assert.NotNull(cities);
        //     Assert.NotEmpty(cities);
        // }

        [Fact]
        public async Task GetCities_WhenNumIsGiven_ShouldReturnAtMostThatMany()
        {
            var client = factory.CreateClient();
            int limit = 5;

            var response = await client.GetAsync($"/city/all?num={limit}");

            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var cities = JsonSerializer.Deserialize<City[]>(content, Constants.CamelCaseJsonOptions);

            Assert.NotNull(cities);
            Assert.True(cities.Length <= limit);
        }

        [Fact]
        public async Task GetCities_WhenNumIsTooLarge_ShouldReturnBadRequest()
        {
            var client = factory.CreateClient();
            int limit = 600;

            var response = await client.GetAsync($"/city/all?num={limit}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(501)]
        public async Task GetCities_WhenNumIsOutOfRange_ShouldReturnValidationProblemDetails(int num)
        {
            var client = factory.CreateClient();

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
        public async Task GetCities_WhenNumIsAtABound_ShouldReturnOk(int num)
        {
            var client = factory.CreateClient();

            var response = await client.GetAsync($"/city/all?num={num}");

            response.EnsureSuccessStatusCode();
            var cities = await response.Content.ReadFromJsonAsync<City[]>(Constants.CamelCaseJsonOptions);
            Assert.NotNull(cities);
            Assert.True(cities.Length <= num);
        }

        /// <summary>
        /// A repository holding the two cities these tests look up, standing in for the DynamoDB table so the
        /// lookups need no AWS credentials. Any other name is a miss, as it would be in the table.
        /// </summary>
        private static ICityRepository StoredCities()
        {
            var cityRepository = Substitute.For<ICityRepository>();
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
