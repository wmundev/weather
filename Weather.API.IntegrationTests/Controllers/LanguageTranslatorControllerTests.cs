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
    public class LanguageTranslatorControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly CustomWebApplicationFactory<Program> _factory;

        public LanguageTranslatorControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task GenerateLanguageFile_WhenCalled_ShouldReturnOkWithoutCallingTheService()
        {
            var mockService = Substitute.For<ILanguageTranslatorService>();

            var client = CreateClientWithMockService(mockService);

            var response = await client.PostAsync("/api/LanguageTranslator/generate", null);

            response.EnsureSuccessStatusCode();
            // A deliberate no-op: generating the files spends AWS Translate credits.
            await mockService.DidNotReceiveWithAnyArgs().GenerateLanguageFileAsync(default);
        }

        private HttpClient CreateClientWithMockService(ILanguageTranslatorService? mockService = null)
        {
            if (mockService == null)
            {
                mockService = Substitute.For<ILanguageTranslatorService>();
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
