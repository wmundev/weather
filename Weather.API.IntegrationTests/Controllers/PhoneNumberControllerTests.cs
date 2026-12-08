using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using PhoneNumbers;
using Weather.API.IntegrationTests.setup;
using weather_backend;
using weather_backend.Models.PhoneService;
using weather_backend.Services.Interfaces;
using Xunit;

namespace Weather.API.IntegrationTests.Controllers
{
    public sealed class PhoneNumberControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private const string path = "/phone-number";
        private readonly CustomWebApplicationFactory<Program> _factory;

        public PhoneNumberControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        [Fact]
        public async Task ValidatePhoneNumber_WhenTheNumberIsAValidMobile_ShouldReturnItsDetails()
        {
            var client = _factory.CreateClient();
            // taken from https://en.wikipedia.org/wiki/Telephone_numbers_in_Australia
            const string input = "+610420 090 000";

            var response = await client.GetAsync($"{path}/phone?phone={input}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var deserialisedJsonResponse = JsonSerializer.Deserialize<ValidatePhoneNumberModel>(await response.Content.ReadAsStringAsync(), Constants.CamelCaseJsonOptions);
            Assert.NotNull(deserialisedJsonResponse);
            Assert.Equal(PhoneNumber.Types.CountryCodeSource.UNSPECIFIED, deserialisedJsonResponse.CountryCode);
            Assert.Equal(PhoneNumberType.MOBILE, deserialisedJsonResponse.NumberType);
            Assert.True(deserialisedJsonResponse.PossibleNumber);
        }

        [Fact]
        public async Task ValidatePhoneNumber_WhenInputIsInvalid_ShouldReturnBadRequest()
        {
            var client = _factory.CreateClient();
            const string input = "implementing_this_feature_was_a_mistake";

            var response = await client.GetAsync($"{path}/phone?phone={input}");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task ValidatePhoneNumber_WhenNumberCannotBeParsed_ShouldReturnProblemDetails()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync($"{path}/phone?phone=not-a-number");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            var problem = JsonSerializer.Deserialize<ProblemDetails>(body, Constants.CamelCaseJsonOptions);
            Assert.NotNull(problem);
            Assert.Equal(400, problem.Status);
            Assert.Equal("Invalid phone number.", problem.Title);
            Assert.Equal("NOT_A_NUMBER", problem.Extensions["errorType"]?.ToString());
            // The reason travels as the parser's ErrorType name, never as the exception text.
            Assert.DoesNotContain("did not seem", body);
        }

        [Fact]
        public async Task ValidatePhoneNumber_WhenServiceFails_ShouldReturn500WithoutExceptionText()
        {
            var phoneService = Substitute.For<IPhoneService>();
            phoneService.ValidatePhoneNumber(Arg.Any<string>())
                .Returns(_ => throw new InvalidOperationException("internal detail"));

            // Production, because Development deliberately shows exception detail to the developer.
            var client = _factory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment(Environments.Production);
                // Only appsettings.Development.json names a region; nothing here calls AWS.
                builder.UseSetting("AWS:Region", "us-east-1");
                builder.ConfigureTestServices(services => services.AddSingleton(phoneService));
            }).CreateClient();

            var response = await client.GetAsync($"{path}/phone?phone=0420090000");

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.DoesNotContain("internal detail", await response.Content.ReadAsStringAsync());
        }
    }
}
