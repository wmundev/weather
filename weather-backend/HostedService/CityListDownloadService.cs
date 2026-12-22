using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using weather_domain.Entities;
using weather_repository.City;

namespace weather_backend.HostedService
{
    /// <summary>
    /// Downloads the city list that <c>GET /city/all</c> reads when a developer's clone does not have it yet.
    /// </summary>
    /// <remarks>
    /// Development only: a deployment ships the file, fetched and checked by <c>scripts/download-city-list.sh</c>
    /// before publishing. In the background so that startup does not wait for it; until it is done the endpoint
    /// answers 503, and the next request after that finds the file.
    /// </remarks>
    public sealed class CityListDownloadService : BackgroundService
    {
        private readonly string _cityListPath;
        private readonly string? _downloadUrl;
        private readonly IHostEnvironment _environment;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<CityListDownloadService> _logger;

        public CityListDownloadService(IHostEnvironment environment, IHttpClientFactory httpClientFactory,
            ILogger<CityListDownloadService> logger, IConfiguration configuration)
            : this(environment, httpClientFactory, logger, configuration["CityList:DownloadUrl"], CityRepository.DefaultCityListPath)
        {
        }

        /// <param name="environment">The host environment; nothing is downloaded outside Development.</param>
        /// <param name="httpClientFactory">Creates the client for the download.</param>
        /// <param name="logger">The logger.</param>
        /// <param name="downloadUrl">Where to download the list from; <c>CityList:DownloadUrl</c>.</param>
        /// <param name="cityListPath">Overrides where the list is written, so tests do not touch the real one.</param>
        internal CityListDownloadService(IHostEnvironment environment, IHttpClientFactory httpClientFactory,
            ILogger<CityListDownloadService> logger, string? downloadUrl, string cityListPath)
        {
            _environment = environment ?? throw new ArgumentNullException(nameof(environment));
            _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _downloadUrl = downloadUrl;
            _cityListPath = Path.GetFullPath(cityListPath ?? throw new ArgumentNullException(nameof(cityListPath)));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_environment.IsDevelopment() || File.Exists(_cityListPath))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_downloadUrl))
            {
                _logger.LogWarning("CityList:DownloadUrl is not set, so the city list is not downloaded and GET /city/all answers 503");
                return;
            }

            // Next to the target, so the final move is a rename and never leaves half a file under the real name.
            var temporaryPath = _cityListPath + ".tmp";

            try
            {
                _logger.LogInformation("No city list at {Path}, downloading it from {Url}", _cityListPath, _downloadUrl);

                if (Path.GetDirectoryName(_cityListPath) is { } directory)
                {
                    Directory.CreateDirectory(directory);
                }

                await DownloadAsync(_downloadUrl, temporaryPath, stoppingToken);
                await CheckAsync(temporaryPath, stoppingToken);
                File.Move(temporaryPath, _cityListPath, overwrite: true);

                _logger.LogInformation("Downloaded the city list to {Path}", _cityListPath);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Shutting down; the next start tries again.
            }
            // Only one endpoint needs the file, so no failure here may stop the host, which is what an exception
            // escaping a BackgroundService does.
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Could not download the city list, so GET /city/all answers 503. Restart to try again");
            }
        }

        private async Task DownloadAsync(string url, string path, CancellationToken cancellationToken)
        {
            using var client = _httpClientFactory.CreateClient();
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var json = new GZipStream(body, CompressionMode.Decompress);
            await using var file = File.Create(path);
            await json.CopyToAsync(file, cancellationToken);
        }

        /// <summary>
        /// Reads the file the way <see cref="CityRepository"/> will, so a broken download is not kept.
        /// </summary>
        private static async Task CheckAsync(string path, CancellationToken cancellationToken)
        {
            await using var file = File.OpenRead(path);
            var cities = await JsonSerializer.DeserializeAsync<City[]>(file, cancellationToken: cancellationToken);
            if (cities is null || !cities.Any(city => city.Country == "AU"))
            {
                throw new JsonException("The downloaded city list has no Australian cities.");
            }
        }
    }
}
