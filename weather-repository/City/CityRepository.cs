using System.Text.Json;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.Logging;
using weather_repository.Entities;

namespace weather_repository.City
{
    public class CityRepository : ICityRepository
    {
        /// <summary>Where the dataset is read from, relative to the working directory.</summary>
        public const string DefaultCityListPath = "Assets/city.list.json";

        private readonly Lock _allCitiesLock = new();
        private readonly string _cityListPath;
        private readonly IDynamoDBContext _dynamoDbContext;
        private readonly ILogger<CityRepository> _logger;

        private IReadOnlyList<weather_domain.Entities.City>? _allCities;

        public CityRepository(IDynamoDBContext amazonDynamoDbClient, ILogger<CityRepository> logger)
            : this(amazonDynamoDbClient, logger, DefaultCityListPath)
        {
        }

        /// <param name="amazonDynamoDbClient">The DynamoDB context for the stored cities.</param>
        /// <param name="logger">The logger.</param>
        /// <param name="cityListPath">Overrides where the dataset is read from, so tests can supply their own.</param>
        internal CityRepository(IDynamoDBContext amazonDynamoDbClient, ILogger<CityRepository> logger, string cityListPath)
        {
            _dynamoDbContext = amazonDynamoDbClient ?? throw new ArgumentNullException(nameof(amazonDynamoDbClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _cityListPath = cityListPath ?? throw new ArgumentNullException(nameof(cityListPath));
        }

        public IEnumerable<weather_domain.Entities.City> GetAllCitiesFromJsonFile()
        {
            // The city dataset is a ~40 MB file. This repository is a singleton, so it is parsed once for the
            // lifetime of the process instead of once per request. A failed load is not kept, unlike with
            // Lazy<T>, so the next call tries again.
            lock (_allCitiesLock)
            {
                return _allCities ??= LoadAllCities();
            }
        }

        public async Task<DynamoDbCity?> GetCity(string name, CancellationToken cancellationToken = default)
        {
            return await _dynamoDbContext.LoadAsync<DynamoDbCity>(name, cancellationToken);
        }

        public async Task SaveRecord(DynamoDbCity obj, CancellationToken cancellationToken = default)
        {
            const int maxAttempts = 3;

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
                try
                {
                    await _dynamoDbContext.SaveAsync(obj, cancellationToken);
                    return;
                }
                catch (ProvisionedThroughputExceededException exception) when (attempt < maxAttempts)
                {
                    // Task.Delay, not Thread.Sleep: this runs on a thread-pool thread that other requests need.
                    var backoff = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
                    _logger.LogWarning(exception, "DynamoDB throughput exceeded saving {CityName}, retrying in {Backoff}", obj.Name, backoff);
                    await Task.Delay(backoff, cancellationToken);
                }

            // Any other AWS failure, and throttling on the final attempt, propagate to the caller - the
            // previous version logged and returned, which let callers treat an unsaved record as saved.
        }

        private IReadOnlyList<weather_domain.Entities.City> LoadAllCities()
        {
            var fullPath = Path.GetFullPath(_cityListPath);

            try
            {
                // Streamed rather than read into a string first: materialising the whole file put a
                // ~40 MB string on the large object heap on every call.
                using var stream = File.OpenRead(fullPath);
                var allCities = JsonSerializer.Deserialize<weather_domain.Entities.City[]>(stream)
                                ?? throw new JsonException("The document is null.");

                _logger.LogInformation("Loaded {CityCount} cities from {Path}", allCities.Length, fullPath);
                return allCities;
            }
            // Thrown, not swallowed: returning an empty list made a deployment without the file look like a
            // successful answer of "no cities".
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                throw new CityDatasetUnavailableException(fullPath, exception);
            }
        }
    }
}
