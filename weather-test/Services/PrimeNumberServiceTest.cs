using weather_backend.Services;
using Xunit;

namespace weather_test.Services
{
    public class PrimeNumberServiceTest
    {
        private readonly PrimeNumberService _sut = new();

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(5)]
        [InlineData(97)]
        // The largest int, and prime: it sits at the edge where i * i would overflow.
        [InlineData(int.MaxValue)]
        public void IsPrime_WhenTheNumberIsPrime_ShouldReturnTrue(int number)
        {
            Assert.True(_sut.IsPrime(number));
        }

        [Theory]
        [InlineData(4)]
        [InlineData(9)]
        [InlineData(100)]
        [InlineData(int.MaxValue - 1)]
        public void IsPrime_WhenTheNumberIsComposite_ShouldReturnFalse(int number)
        {
            Assert.False(_sut.IsPrime(number));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(0)]
        [InlineData(-7)]
        [InlineData(int.MinValue)]
        public void IsPrime_WhenTheNumberIsBelowTwo_ShouldReturnFalse(int number)
        {
            Assert.False(_sut.IsPrime(number));
        }

        [Fact]
        public void FindMaxOfSeededRandomList_WhenCalledTwice_ShouldReturnTheSameMaximum()
        {
            var first = _sut.FindMaxOfSeededRandomList();
            var second = _sut.FindMaxOfSeededRandomList();

            Assert.Equal(first, second);
            Assert.True(first > 0);
        }
    }
}
