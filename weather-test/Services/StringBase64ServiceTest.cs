using weather_backend.Services;
using Xunit;

namespace weather_test.Services
{
    public class StringBase64ServiceTest
    {
        private readonly StringBase64Service _sut = new();

        [Fact]
        public void Encode_WhenGivenText_ShouldReturnItsUtf8Base64()
        {
            Assert.Equal("SGVsbG8gd29ybGQ=", _sut.Encode("Hello world"));
        }

        [Fact]
        public void Encode_WhenGivenNonAsciiText_ShouldEncodeItsUtf8Bytes()
        {
            Assert.Equal("Y2Fmw6k=", _sut.Encode("café"));
        }

        [Fact]
        public void TryDecode_WhenTheInputIsValidBase64_ShouldReturnTheText()
        {
            var decoded = _sut.TryDecode("SGVsbG8gd29ybGQ=", out var text);

            Assert.True(decoded);
            Assert.Equal("Hello world", text);
        }

        [Theory]
        [InlineData("not-base64!")]
        [InlineData("abc")]
        public void TryDecode_WhenTheInputIsNotBase64_ShouldReturnFalse(string input)
        {
            var decoded = _sut.TryDecode(input, out var text);

            Assert.False(decoded);
            Assert.Null(text);
        }

        [Fact]
        public void TryDecode_WhenGivenEncodeOutput_ShouldRoundTrip()
        {
            Assert.True(_sut.TryDecode(_sut.Encode("round trip ✓"), out var text));
            Assert.Equal("round trip ✓", text);
        }
    }
}
