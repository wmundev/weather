using System.Threading;
using System.Threading.Tasks;

namespace weather_backend.Services.Interfaces
{
    public interface IEmailService
    {
        /// <summary>
        /// Sends an email. The returned task completes only once the message has been handed to the SMTP server.
        /// </summary>
        Task SendEmail(string subject, string body, string receiver, CancellationToken cancellationToken = default);
    }
}
