using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using weather_backend.Contracts.Responses;
using weather_domain.Entities;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public class CityControllerTests(CustomWebApplicationFactory<Program> factory) : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        [Fact]
        public async Task GetCityInformation()
        {
            var client = factory.CreateClient();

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
        public async Task GetCityInformation_NotFoundTest()
        {
            var client = factory.CreateClient();

            var response = await client.GetAsync("/city/NonExistentCity");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetCityInformation_CaseSensitiveTest()
        {
            var client = factory.CreateClient();

            var response = await client.GetAsync("/city/melbourne");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetCityInformation_SpecialCharactersTest()
        {
            var client = factory.CreateClient();

            var response = await client.GetAsync("/city/Khallat%20al%20Mayyah");

            response.EnsureSuccessStatusCode();

            var stringResponse = await response.Content.ReadAsStringAsync();
            var weatherData = JsonSerializer.Deserialize<CityResponse>(stringResponse, Constants.CamelCaseJsonOptions);

            Assert.Equal("Khallat al Mayyah", weatherData?.Name);
        }

        [Fact]
        public async Task GetCityInformation_EmptyStringTest()
        {
            var client = factory.CreateClient();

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
        public async Task GetCities_WithNum_ReturnsCount()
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
        public async Task GetCities_TooLarge_ReturnsBadRequest()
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
    }
}
