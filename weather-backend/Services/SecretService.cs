using System;
using System.Text.Json;
using System.Threading.Tasks;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using weather_backend.Models;
using weather_backend.Services.Interfaces;

namespace weather_backend.Services
{
    public sealed class SecretService : ISecretService
    {
        private const string SecretsCacheKey = "secrets:parsed";

        private readonly ILogger<SecretService> _logger;
        private readonly SecretMemoryCache _memoryCache;
        private readonly IAmazonSimpleSystemsManagement _ssmClient;

        public SecretService(IAmazonSimpleSystemsManagement ssmClient, SecretMemoryCache memoryCache, ILogger<SecretService> logger)
        {
            _ssmClient = ssmClient ?? throw new ArgumentNullException(nameof(ssmClient));
            _memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// How long a secret is served from memory before Parameter Store is asked again. Absolute rather than
        /// sliding: a sliding window is renewed by every read, so on a busy instance a rotated secret was never
        /// picked up until the process restarted.
        /// </summary>
        public static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

        public async Task<AllSecrets> GetSecrets()
        {
            // The parsed document is cached, not just the raw string: every weather request reads the API
            // key, and deserialising the JSON on each of them was wasted work. Only the parsed document is
            // cached - the raw string is fetched uncached here, so the secret is not held twice.
            if (_memoryCache.Cache.TryGetValue(SecretsCacheKey, out AllSecrets? cachedSecrets) && cachedSecrets is not null)
            {
                return cachedSecrets;
            }

            _logger.LogDebug("Secrets document not cached, fetching from Parameter Store");
            var document = await FetchSecretValue(Constants.SECRETS_KEY);

            AllSecrets? secrets;
            try
            {
                secrets = JsonSerializer.Deserialize<AllSecrets>(document);
            }
            catch (JsonException ex)
            {
                // Every member of AllSecrets is required, so a partial or malformed document throws here.
                // Surface it as a configuration problem rather than a bare JSON error.
                throw InvalidSecretsDocument(ex);
            }

            if (secrets is null)
            {
                throw InvalidSecretsDocument(null);
            }

            _memoryCache.Cache.Set(SecretsCacheKey, secrets, CacheEntryOptions());

            return secrets;
        }

        public async Task<string> FetchSecret(string secretKey)
        {
            var cacheKey = $"secret_{secretKey}";

            if (_memoryCache.Cache.TryGetValue(cacheKey, out string? cacheValue) && cacheValue is not null)
            {
                _logger.LogDebug("Secret {SecretKey} served from cache", secretKey);
                return cacheValue;
            }

            _logger.LogDebug("Secret {SecretKey} not cached, fetching from Parameter Store", secretKey);
            var fetchedValue = await FetchSecretValue(secretKey);

            _memoryCache.Cache.Set(cacheKey, fetchedValue, CacheEntryOptions());

            return fetchedValue;
        }

        /// <remarks>
        /// <see cref="SecretMemoryCache"/> is a private cache whose size limit counts entries, not bytes, so each
        /// entry declares a size of 1. It is not the shared, byte-sized IMemoryCache.
        /// </remarks>
        internal static MemoryCacheEntryOptions CacheEntryOptions()
        {
            return new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(CacheDuration)
                .SetSize(1);
        }

        /// <summary>
        /// Reads a parameter from Parameter Store without touching the cache.
        /// </summary>
        private async Task<string> FetchSecretValue(string secretKey)
        {
            var parameterStoreValue = await FetchSecretFromParameterStore(secretKey);
            var fetchedValue = parameterStoreValue?.Parameter?.Value;

            // An empty parameter is a deployment problem. Caching it would repeat the failure until the
            // entry expired and surface it far away from the cause, so fail fast instead.
            if (string.IsNullOrEmpty(fetchedValue))
            {
                throw new InvalidOperationException($"SSM parameter '{secretKey}' has no value.");
            }

            return fetchedValue;
        }

        private static InvalidOperationException InvalidSecretsDocument(Exception? innerException)
        {
            return new InvalidOperationException(
                $"SSM parameter '{Constants.SECRETS_KEY}' does not contain a valid {nameof(AllSecrets)} document.", innerException);
        }

        private async Task<GetParameterResponse> FetchSecretFromParameterStore(string secretKey)
        {
            var getParameterRequest = new GetParameterRequest { Name = secretKey, WithDecryption = true };
            var secret = await _ssmClient.GetParameterAsync(getParameterRequest);
            return secret;
        }
    }
}
