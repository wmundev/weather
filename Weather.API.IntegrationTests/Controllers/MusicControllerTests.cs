using System.Net;
using System.Threading.Tasks;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public class MusicControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly CustomWebApplicationFactory<Program> _factory;

        public MusicControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task GetSongTitle_WhenCalled_ShouldReturnThePlaceholder()
        {
            var response = await _factory.CreateClient().GetAsync("/api/music/song-title");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Surrounded", await response.Content.ReadAsStringAsync());
        }
    }
}
