using weather_backend.Services;
using Xunit;

namespace weather_test.Services
{
    public sealed class PhoneServiceTest
    {
        [Theory]
        [InlineData("+61420090000", 61)]
        [InlineData("0420090000", 61)] // No calling code: read as Australian.
        [InlineData("+14155552671", 1)]
        [InlineData("+442079460000", 44)]
        public void ValidatePhoneNumber_WhenTheNumberParses_ShouldReturnItsCallingCode(string phone, int expected)
        {
            Assert.Equal(expected, new PhoneService().ValidatePhoneNumber(phone).CountryCode);
        }
    }
}
