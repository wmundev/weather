using System;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using weather_backend.Services.Interfaces;

namespace weather_backend.Services
{
    public class GeolocationService : IGeolocationService
    {
        [SuppressMessage("Minor Vulnerability", "S5332:Using clear-text protocols is security-sensitive",
            Justification = "ip-api.com's free tier does not serve HTTPS. Only the caller's IP address is sent, and no credentials.")]
        [SuppressMessage("Minor Code Smell", "S1075:URIs should not be hardcoded",
            Justification = "The endpoint passes this provider's response body through, so another address would change the API.")]
        private const string BaseUrl = "http://ip-api.com/json";
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public GeolocationService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        }

        public string GetIpAddress()
        {
            var clientIpAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
            return clientIpAddress ?? "";
        }

        /// <summary>
        /// Looks up the caller's location, or returns null when the remote IP address is unavailable
        /// (for example when the request did not arrive over a socket).
        /// </summary>
        /// <exception cref="HttpRequestException">The lookup service could not be reached or answered with a failure.</exception>
        public async Task<string?> GetLocation(CancellationToken cancellationToken = default)
        {
            var clientIpAddress = GetIpAddress();
            if (string.IsNullOrEmpty(clientIpAddress))
            {
                return null;
            }

            return await _httpClient.GetStringAsync($"{BaseUrl}/{clientIpAddress}", cancellationToken);
        }
    }
}
