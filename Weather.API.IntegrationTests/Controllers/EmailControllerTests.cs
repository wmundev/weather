using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using weather_backend.ActionFilter;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public class EmailControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly CustomWebApplicationFactory<Program> _factory;

        public EmailControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        private const string ApiKey = "test-email-code-key";

        [Fact]
        public async Task GetEmailCode_WhenTheApiKeyIsValid_ShouldReturnThePlaceholder()
        {
            var response = await CreateClient(ApiKey).SendAsync(Request(ApiKey));

            response.EnsureSuccessStatusCode();
            Assert.Equal("{\"id\":1,\"code\":\"482913\",\"email\":\"placeholder@example.com\"}", await response.Content.ReadAsStringAsync());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("wrong-key")]
        [InlineData("test-email-code-key-but-longer")]
        public async Task GetEmailCode_WhenTheApiKeyIsMissingOrWrong_ShouldReturn401(string? suppliedKey)
        {
            var client = CreateClient(ApiKey);

            var response = await client.SendAsync(Request(suppliedKey));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetEmailCode_WhenNoApiKeyIsConfigured_ShouldReturn503()
        {
            var client = CreateClient(configuredKey: null);

            var response = await client.SendAsync(Request("anything"));

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        private static HttpRequestMessage Request(string? apiKey)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/email/code");
            if (apiKey is not null)
            {
                request.Headers.Add(RequireApiKeyAttribute.HeaderName, apiKey);
            }

            return request;
        }

        private HttpClient CreateClient(string? configuredKey)
        {
            return _factory.WithWebHostBuilder(builder =>
            {
                // Added last so it wins over appsettings, user secrets and environment variables. Blank rather
                // than absent when unconfigured, so a key set on the developer's machine cannot leak in.
                builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["EmailCode:ApiKey"] = configuredKey ?? "" }));
            }).CreateClient();
        }
    }
}
