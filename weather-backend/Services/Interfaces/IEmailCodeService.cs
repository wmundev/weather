using weather_backend.Contracts.Responses;

namespace weather_backend.Services.Interfaces
{
    public interface IEmailCodeService
    {
        /// <summary>
        /// Returns a fixed placeholder email code; nothing stores real ones yet.
        /// </summary>
        EmailCodeResponse GetEmailCode();
    }
}
