using Amazon.DynamoDBv2.DataModel;
using weather_repository.Entities;

namespace weather_repository.EmailCode
{
    public class EmailCodeRepository : IEmailCodeRepository
    {
        // The demo table holds one well-known item; this is its key.
        private const int EmailCodeId = 1177876938;

        private readonly IDynamoDBContext _dynamoDbContext;

        public EmailCodeRepository(IDynamoDBContext dynamoDbContext)
        {
            _dynamoDbContext = dynamoDbContext ?? throw new ArgumentNullException(nameof(dynamoDbContext));
        }

        public Task<EmailCodeEntity> LoadEmailCode(CancellationToken cancellationToken = default)
        {
            return _dynamoDbContext.LoadAsync<EmailCodeEntity>(EmailCodeId, cancellationToken);
        }
    }
}
