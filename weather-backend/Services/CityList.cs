using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using weather_backend.Services.Interfaces;
using weather_domain.Entities;
using weather_repository.City;
using weather_repository.Entities;
using weather_repository.Extensions;

namespace weather_backend.Services
{
    public class CityList : ICityList
    {
        private readonly ILogger<CityList> _logger;
        private readonly IMemoryCache _memoryCache;
        private readonly ICityRepository _cityRepository;


        public CityList(ILogger<CityList> logger, IMemoryCache memoryCache, ICityRepository cityRepository)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
            _cityRepository = cityRepository ?? throw new ArgumentNullException(nameof(cityRepository));
        }


        public async Task PopulateDynamoDbDatabase(CancellationToken cancellationToken = default)
        {
            var allCities = _cityRepository.GetAllCitiesFromJsonFile();

            foreach (var city in allCities)
                await _cityRepository.SaveRecord(city.ToDynamoDbCity(), cancellationToken);
        }

        public IEnumerable<City> GetAllCitiesInAustralia()
        {
            const string AUSTRALIA_COUNTRY_CODE = "AU";
            var allCities = _cityRepository.GetAllCitiesFromJsonFile();
            var australiaCities = allCities.Where(city => city.Country == AUSTRALIA_COUNTRY_CODE);
            return australiaCities;
        }

        public async Task<DynamoDbCity?> GetCityInfo(string name, CancellationToken cancellationToken = default)
        {
            // The key is prefixed because the cache is shared, and the name comes straight from the route.
            var cacheKey = $"city:{name}";

            if (_memoryCache.TryGetValue(cacheKey, out DynamoDbCity? cachedCity))
            {
                return cachedCity;
            }

            _logger.LogDebug("Cache miss for city {CityName}, fetching from DynamoDB", name);

            var result = await _cityRepository.GetCity(name, cancellationToken);

            // Misses are not cached: an unknown name is usually a typo or a probe, and caching them
            // would let arbitrary input grow the shared cache without bound.
            if (result is not null)
            {
                var cacheEntryOptions = new MemoryCacheEntryOptions()
                    .SetSlidingExpiration(TimeSpan.FromSeconds(60))
                    .SetAbsoluteExpiration(TimeSpan.FromSeconds(120))
                    // The shared cache is sized in approximate bytes; a city record is well under a kilobyte.
                    .SetSize(1024);

                _memoryCache.Set(cacheKey, result, cacheEntryOptions);
            }

            return result;
        }
    }
}
