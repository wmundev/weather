using System.Threading;
using System.Threading.Tasks;

namespace weather_backend.Services.Interfaces
{
    public interface IGeolocationService
    {
        /// <summary>
        /// Returns the caller's remote IP address, or an empty string when it is unavailable.
        /// </summary>
        string GetIpAddress();

        /// <summary>
        /// Returns the caller's location, or null when the remote IP address is unavailable.
        /// </summary>
        /// <exception cref="System.Net.Http.HttpRequestException">The lookup service could not be reached or answered with a failure.</exception>
        Task<string?> GetLocation(CancellationToken cancellationToken = default);
    }
}
