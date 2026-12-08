using System.Threading.Tasks;
using weather_backend.Models;

namespace weather_backend.Services.Interfaces
{
    public interface ISecretService
    {
        /// <summary>
        /// Returns the raw value of a Parameter Store parameter, cached for an hour from when it was fetched.
        /// </summary>
        public Task<string> FetchSecret(string secretKey);

        /// <summary>
        /// Returns the application secrets document, parsed once and cached for an hour from when it was fetched,
        /// so a rotated secret is picked up without a restart.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">The parameter is empty or not a valid secrets document.</exception>
        public Task<AllSecrets> GetSecrets();
    }
}
