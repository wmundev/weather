using System;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using weather_backend;
using weather_backend.Models;
using weather_backend.Services.Interfaces;
using weather_backend.Services.Scheduler;
using weather_domain.Entities;
using weather_test.TestHelpers;
using Xunit;

namespace weather_test.Services
{
    public sealed class SchedulerTest
    {
        private readonly IEmailService _emailService = Substitute.For<IEmailService>();
        private readonly ICurrentWeatherData _currentWeatherData = Substitute.For<ICurrentWeatherData>();
        private readonly ISecretService _secretService = Substitute.For<ISecretService>();

        /// <summary>
        /// DoWork is protected; this exposes it so the job body can be run without waiting for 22:00 UTC.
        /// </summary>
        private sealed class TestableScheduler(IEmailService emailService, ICurrentWeatherData currentWeatherData, ISecretService secretService)
            : Scheduler(emailService, currentWeatherData, new RecordingLogger<Scheduler>(), secretService)
        {
            public Task RunOnce(CancellationToken cancellationToken)
            {
                return DoWork(cancellationToken);
            }
        }

        private static WeatherData Melbourne()
        {
            return new WeatherData
            {
                Name = "Melbourne",
                Coord = new Coordinate { Latitude = -37.8136, Longitude = 144.9631 },
                Weather = new[] { new Weather { Id = 800, Main = "Clear", Description = "clear sky", Icon = "01n" } },
                Main = new MainWeather { Temp = 15.5, Humidity = 70 },
                Wind = new Wind { Speed = 5.0, Degrees = 180 },
                Clouds = new Cloud { All = 0 },
                Sys = new WeatherSystem { Country = "AU", Sunrise = 1613850973, Sunset = 1613898712 }
            };
        }

        [Fact]
        public async Task DoWork_WhenRun_ShouldEmailTheDigestWithTheStoppingToken()
        {
            using var stopping = new CancellationTokenSource();
            _currentWeatherData.GetCurrentWeatherDataByCityId(Constants.DEFAULT_CITY_ID, stopping.Token).Returns(Melbourne());
            _secretService.GetSecrets().Returns(new AllSecrets
            {
                OpenWeatherApiKey = "unused",
                SMTPUsername = "digest@example.com",
                SMTPPassword = "unused"
            });
            var sut = new TestableScheduler(_emailService, _currentWeatherData, _secretService);

            await sut.RunOnce(stopping.Token);

            await _emailService.Received(1).SendEmail(
                "Melbourne Current Weather",
                Arg.Is<string>(body => body.Contains("Humidity: 70", StringComparison.Ordinal)),
                "digest@example.com",
                stopping.Token);
        }

        [Fact]
        public void Constructor_WhenTheEmailServiceIsNull_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new TestableScheduler(null!, _currentWeatherData, _secretService));
        }
    }
}
