using weather_backend.Services;
using Xunit;

namespace weather_test.Services
{
    public class EmailCodeServiceTest
    {
        [Fact]
        public void GetEmailCode_WhenCalled_ShouldReturnAPlaceholderAddressThatBelongsToNobody()
        {
            var result = new EmailCodeService().GetEmailCode();

            Assert.NotNull(result.Code);
            Assert.EndsWith("@example.com", result.Email);
        }
    }
}
