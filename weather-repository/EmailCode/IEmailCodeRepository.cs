using weather_repository.Entities;

namespace weather_repository.EmailCode
{
    public interface IEmailCodeRepository
    {
        Task<EmailCodeEntity> LoadEmailCode(CancellationToken cancellationToken = default);
    }
}
