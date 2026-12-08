using System.Threading;
using System.Threading.Tasks;
using weather_backend.Contracts.Responses;

namespace weather_backend.Services.Interfaces
{
    public interface IEmailCodeService
    {
        /// <summary>
        /// Loads the stored email code, or returns null when the item is not in the table.
        /// </summary>
        Task<EmailCodeResponse?> GetEmailCodeAsync(CancellationToken cancellationToken = default);
    }
}
