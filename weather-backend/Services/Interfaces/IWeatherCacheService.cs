using System;
using System.Threading;
using System.Threading.Tasks;
using weather_backend.Contracts.Requests;
using weather_backend.Models;

namespace weather_backend.Services.Interfaces
{
    public interface IWeatherCacheService
    {
        /// <summary>
        /// Returns the cached weather data for <paramref name="cacheKey"/>, or runs <paramref name="fetch"/> and caches
        /// its result for an hour. Concurrent misses for the same key share a single fetch.
        /// </summary>
        /// <remarks>Failures are not cached: a fetch that throws leaves the key empty for the next caller.</remarks>
        ValueTask<WeatherData> GetOrFetchAsync(string cacheKey, Func<CancellationToken, Task<WeatherData>> fetch,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Generate cache key for coordinates query
        /// </summary>
        string GenerateCacheKey(CoordinatesWeatherRequestDto request);

        /// <summary>
        /// Generate cache key for city name query
        /// </summary>
        string GenerateCacheKey(CityNameWeatherRequestDto request);

        /// <summary>
        /// Generate cache key for city ID query
        /// </summary>
        string GenerateCacheKey(CityIdWeatherRequestDto request);

        /// <summary>
        /// Generate cache key for ZIP code query
        /// </summary>
        string GenerateCacheKey(ZipCodeWeatherRequestDto request);
    }
}
