using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Weather.API.IntegrationTests.setup;
using Xunit;

namespace Weather.API.IntegrationTests
{
    /// <summary>
    /// The 429 and 500 responses used to be declared by an attribute pair copied onto every controller; the
    /// convention now declares them. ApiExplorer is what Swashbuckle reads to write api.yaml, so these assert
    /// on what it sees.
    /// </summary>
    public sealed class StandardErrorResponsesConventionTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly CustomWebApplicationFactory<Program> _factory;

        public StandardErrorResponsesConventionTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Theory]
        [InlineData(429)]
        [InlineData(500)]
        public void ApiDescriptions_WhenTheConventionIsRegistered_ShouldDeclareStatusAsProblemDetailsOnEveryAction(int statusCode)
        {
            var descriptions = _factory.Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>()
                .ApiDescriptionGroups.Items.SelectMany(group => group.Items).ToList();

            Assert.NotEmpty(descriptions);
            Assert.All(descriptions, description =>
            {
                var response = Assert.Single(description.SupportedResponseTypes, type => type.StatusCode == statusCode);
                Assert.Equal(typeof(ProblemDetails), response.Type);
            });
        }

        [Fact]
        public void ApiDescriptions_WhenAnActionDeclaresItsOwnOutcomes_ShouldKeepThemAlongsideTheStandardOnes()
        {
            var descriptions = _factory.Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>()
                .ApiDescriptionGroups.Items.SelectMany(group => group.Items);

            var location = Assert.Single(descriptions, description => description.RelativePath == "geolocation/location");
            var statusCodes = location.SupportedResponseTypes.Select(type => type.StatusCode).ToList();

            Assert.Equal([429, 500, 200, 400, 502, 503], statusCodes);
        }
    }
}
