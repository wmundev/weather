using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;

namespace weather_backend.Services
{
    /// <summary>
    /// A cache private to <see cref="SecretService"/>, kept apart from the shared IMemoryCache so secrets are never
    /// evicted by weather traffic. Its size limit counts entries, not bytes.
    /// </summary>
    public class SecretMemoryCache
    {
        public SecretMemoryCache() : this(null)
        {
        }

        /// <param name="clock">Overrides the cache's clock, so tests can move time past an expiry.</param>
        internal SecretMemoryCache(ISystemClock? clock)
        {
            Cache = new MemoryCache(
                new MemoryCacheOptions
                {
                    SizeLimit = 1024,
                    Clock = clock
                });
        }

        public MemoryCache Cache { get; }
    }
}
