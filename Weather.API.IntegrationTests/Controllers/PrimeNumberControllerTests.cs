using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ConfigCat.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public sealed class PrimeNumberControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private const string path = "/api/prime-number";
        private readonly CustomWebApplicationFactory<Program> _factory;

        public PrimeNumberControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Theory]
        [InlineData("2")]
        [InlineData("3")]
        [InlineData("5")]
        [InlineData("7")]
        [InlineData("83")]
        [InlineData("89")]
        [InlineData("97")]
        // The largest int, and prime: the old loop ran ~2 billion iterations to answer this. It also sits
        // at the edge where i * i would overflow.
        [InlineData("2147483647")]
        public async Task GetPrimeNumber_WhenTheNumberIsPrime_ShouldReturnTrue(string input)
        {
            var mockConfigCat = Substitute.For<IConfigCatClient>();
            mockConfigCat.GetValueAsync("primenumber", false, Arg.Any<User?>(), Arg.Any<CancellationToken>()).Returns(true);

            var client = CreateClientWithMockConfigCat(mockConfigCat);

            var response = await client.GetAsync($"{path}?number={input}");

            response.EnsureSuccessStatusCode();
            Assert.Equal("true", await response.Content.ReadAsStringAsync());
        }

        [Theory]
        [InlineData("1")]
        [InlineData("0")]
        [InlineData("-7")]
        [InlineData("-2147483648")]
        [InlineData("4")]
        [InlineData("2147483646")]
        [InlineData("6")]
        [InlineData("9")]
        [InlineData("84")]
        [InlineData("90")]
        [InlineData("100")]
        public async Task GetPrimeNumber_WhenTheNumberIsNotPrime_ShouldReturnFalse(string input)
        {
            var mockConfigCat = Substitute.For<IConfigCatClient>();
            mockConfigCat.GetValueAsync("primenumber", false, Arg.Any<User?>(), Arg.Any<CancellationToken>()).Returns(true);

            var client = CreateClientWithMockConfigCat(mockConfigCat);

            var response = await client.GetAsync($"{path}?number={input}");

            response.EnsureSuccessStatusCode();
            Assert.Equal("false", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task GetPrimeNumber_WhenTheFeatureIsDisabled_ShouldReturnBadRequest()
        {
            var mockConfigCat = Substitute.For<IConfigCatClient>();
            mockConfigCat.GetValueAsync("primenumber", false, Arg.Any<User?>(), Arg.Any<CancellationToken>()).Returns(false);

            var client = CreateClientWithMockConfigCat(mockConfigCat);

            var response = await client.GetAsync($"{path}?number=7");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("Not enabled", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task GetPrimeNumber_WhenCalled_ShouldPassTheRequestCancellationTokenToConfigCat()
        {
            var mockConfigCat = Substitute.For<IConfigCatClient>();
            CancellationToken receivedToken = default;
            mockConfigCat.GetValueAsync("primenumber", false, Arg.Any<User?>(), Arg.Do<CancellationToken>(token => receivedToken = token))
                .Returns(true);

            var client = CreateClientWithMockConfigCat(mockConfigCat);

            var response = await client.GetAsync($"{path}?number=7");

            response.EnsureSuccessStatusCode();
            // The action's token is HttpContext.RequestAborted, which can be cancelled; a default token cannot.
            Assert.True(receivedToken.CanBeCanceled);
        }

        [Fact]
        public async Task FastestIteratingOverList_WhenCalled_ShouldReturnOk()
        {
            // The route never reads the flag, but the controller still takes a ConfigCat client; a real one
            // needs a valid SDK key, so substitute it.
            var client = CreateClientWithMockConfigCat();

            var response = await client.GetAsync($"{path}/haha");

            response.EnsureSuccessStatusCode();
        }

        private HttpClient CreateClientWithMockConfigCat(IConfigCatClient? mockConfigCat = null)
        {
            if (mockConfigCat == null)
            {
                mockConfigCat = Substitute.For<IConfigCatClient>();
            }

            return _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton(mockConfigCat);
                });
            }).CreateClient();
        }
    }
}
