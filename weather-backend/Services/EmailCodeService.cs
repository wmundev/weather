using System;
using System.Threading;
using System.Threading.Tasks;
using weather_backend.Contracts.Responses;
using weather_backend.Services.Interfaces;
using weather_repository.EmailCode;

namespace weather_backend.Services
{
    public sealed class EmailCodeService : IEmailCodeService
    {
        private readonly IEmailCodeRepository _emailCodeRepository;

        public EmailCodeService(IEmailCodeRepository emailCodeRepository)
        {
            _emailCodeRepository = emailCodeRepository ?? throw new ArgumentNullException(nameof(emailCodeRepository));
        }

        public async Task<EmailCodeResponse?> GetEmailCodeAsync(CancellationToken cancellationToken = default)
        {
            // DynamoDBContext.LoadAsync returns null for a missing item despite its non-nullable signature.
            var entity = await _emailCodeRepository.LoadEmailCode(cancellationToken);
            return entity is null ? null : EmailCodeResponse.From(entity);
        }
    }
}
