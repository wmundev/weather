using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public sealed class EnglishWordControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private const string path = "/api/v1/word/capitalize-first-word";
        private readonly CustomWebApplicationFactory<Program> _factory;

        public EnglishWordControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task CapitalizeFirstWord_WhenGivenWords_ShouldCapitalizeEach()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync($"{path}?input=hello%20world");

            response.EnsureSuccessStatusCode();
            Assert.Equal("Hello World", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task CapitalizeFirstWord_WhenInputHasAConjunction_ShouldLeaveItLowercase()
        {
            var client = _factory.CreateClient();
            var query = new Dictionary<string, string> { { "input", "hello world and goodbye world" } };

            var response = await client.GetAsync(QueryHelpers.AddQueryString(path, query!));

            Assert.Equal("Hello World and Goodbye World", await response.Content.ReadAsStringAsync());
        }

        [Theory]
        [InlineData("hello  world", "Hello  World")]
        [InlineData(" hello", " Hello")]
        [InlineData("hello ", "Hello ")]
        public async Task CapitalizeFirstWord_WhenInputHasEmptyWords_ShouldPreserveSpacing(string input, string expected)
        {
            var client = _factory.CreateClient();
            var query = new Dictionary<string, string> { { "input", input } };

            var response = await client.GetAsync(QueryHelpers.AddQueryString(path, query!));

            // Consecutive or edge spaces used to throw on an empty word and answer 500.
            response.EnsureSuccessStatusCode();
            Assert.Equal(expected, await response.Content.ReadAsStringAsync());
        }
    }
}
