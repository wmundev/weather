using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using weather_backend.Services.Interfaces;

namespace weather_backend.Services.Scheduler
{
    public class Scheduler : CronJobService
    {
        private readonly ICurrentWeatherData _currentWeatherData;
        private readonly IEmailService _emailService;
        private readonly ILogger<Scheduler> _logger;
        private readonly ISecretService _secretService;

        public Scheduler(IEmailService emailService, ICurrentWeatherData currentWeatherData, ILogger<Scheduler> logger,
            ISecretService secretService) :
            base(Constants.CRON_EXPRESSION_SCHEDULE_JOB, TimeZoneInfo.Utc, logger)
        {
            _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
            _currentWeatherData = currentWeatherData ?? throw new ArgumentNullException(nameof(currentWeatherData));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _secretService = secretService ?? throw new ArgumentNullException(nameof(secretService));
        }

        protected override async Task DoWork(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Executing schedule");
            var weatherData = await _currentWeatherData.GetCurrentWeatherDataByCityId(Constants.DEFAULT_CITY_ID, cancellationToken);
            // The digest goes to the sending account itself.
            var receiverEmail = (await _secretService.GetSecrets()).SMTPUsername;

            await _emailService.SendEmail($"{weatherData.Name} Current Weather",
                $"Current Temperature: {weatherData.Main.Temp}, Humidity: {weatherData.Main.Humidity}",
                receiverEmail, cancellationToken);
        }
    }
}
