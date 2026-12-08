using System.Net;
using System.Threading.Tasks;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public sealed class StringBase64ControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private const string path = "/api/stringbase64";
        private readonly CustomWebApplicationFactory<Program> _factory;

        public StringBase64ControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task DecodeBase64_WhenInputIsValidBase64_ShouldReturnTheDecodedText()
        {
            var client = _factory.CreateClient();
            var input = "SGVsbG8gd29ybGQ="; // "Hello world" in Base64

            var response = await client.GetAsync($"{path}/decodebase64?stringToDecode={input}");

            response.EnsureSuccessStatusCode();
            Assert.Equal("Hello world", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task EncodeBase64_WhenGivenText_ShouldReturnBase64()
        {
            var client = _factory.CreateClient();
            var input = "Hello world";

            var response = await client.GetAsync($"{path}/encodebase64?stringToEncode={input}");

            response.EnsureSuccessStatusCode();
            Assert.Equal("SGVsbG8gd29ybGQ=", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task EncodeBase64_WhenInputIsMissing_ShouldReturn400()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync($"{path}/encodebase64");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        [Theory]
        [InlineData("not-base64!")]
        [InlineData("abc")]
        public async Task DecodeBase64_WhenInputIsNotBase64_ShouldReturn400(string input)
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync($"{path}/decodebase64?stringToDecode={input}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
