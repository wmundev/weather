using System;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using weather_backend.Services;
using weather_repository.EmailCode;
using weather_repository.Entities;
using Xunit;

namespace weather_test.Services
{
    public class EmailCodeServiceTest
    {
        private readonly IEmailCodeRepository _repository = Substitute.For<IEmailCodeRepository>();

        [Fact]
        public async Task GetEmailCodeAsync_WhenTheCodeIsStored_ShouldMapEveryField()
        {
            _repository.LoadEmailCode().Returns(new EmailCodeEntity { Id = 123, Code = "TEST-CODE", Email = "test@example.com" });
            var sut = new EmailCodeService(_repository);

            var result = await sut.GetEmailCodeAsync();

            Assert.NotNull(result);
            Assert.Equal(123, result.Id);
            Assert.Equal("TEST-CODE", result.Code);
            Assert.Equal("test@example.com", result.Email);
        }

        [Fact]
        public async Task GetEmailCodeAsync_WhenTheItemIsMissing_ShouldReturnNull()
        {
            // DynamoDBContext.LoadAsync answers a missing item with null despite its signature.
            _repository.LoadEmailCode().Returns((EmailCodeEntity)null!);
            var sut = new EmailCodeService(_repository);

            var result = await sut.GetEmailCodeAsync();

            Assert.Null(result);
        }

        [Fact]
        public async Task GetEmailCodeAsync_WhenGivenACancellationToken_ShouldPassItToTheRepository()
        {
            using var cancellation = new CancellationTokenSource();
            _repository.LoadEmailCode(cancellation.Token).Returns(new EmailCodeEntity { Id = 123, Code = "TEST-CODE", Email = "test@example.com" });
            var sut = new EmailCodeService(_repository);

            var result = await sut.GetEmailCodeAsync(cancellation.Token);

            Assert.NotNull(result);
            await _repository.Received(1).LoadEmailCode(cancellation.Token);
        }

        [Fact]
        public void Constructor_WhenTheRepositoryIsNull_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new EmailCodeService(null!));
        }
    }
}
