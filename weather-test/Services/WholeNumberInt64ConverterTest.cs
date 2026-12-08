using System.Text.Json;
using weather_domain.Serialization;
using Xunit;

namespace weather_test.Services
{
    /// <summary>
    /// Exercises the converter directly, on a bare <see cref="long"/>. <see cref="CityDeserializationTest"/> covers it
    /// through the city id it is attached to.
    /// </summary>
    public class WholeNumberInt64ConverterTest
    {
        private static readonly JsonSerializerOptions Options = new() { Converters = { new WholeNumberInt64Converter() } };

        [Theory]
        [InlineData("0", 0L)]
        [InlineData("-136256", -136256L)]
        [InlineData("-136256.0", -136256L)]
        [InlineData("9223372036854775807", long.MaxValue)]
        [InlineData("9223372036854775807.0", long.MaxValue)]
        [InlineData("-9223372036854775808.0", long.MinValue)]
        public void Read_WhenTheNumberIsAWholeInt64_ShouldReturnIt(string json, long expected)
        {
            Assert.Equal(expected, JsonSerializer.Deserialize<long>(json, Options));
        }

        [Theory]
        [InlineData("0.5")]
        [InlineData("9223372036854775808")]
        [InlineData("-9223372036854775809.0")]
        [InlineData("true")]
        [InlineData("null")]
        public void Read_WhenTheValueIsNotAWholeInt64_ShouldThrowJsonException(string json)
        {
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<long>(json, Options));
        }

        [Fact]
        public void Write_WhenGivenALong_ShouldWriteAPlainNumber()
        {
            Assert.Equal("136256", JsonSerializer.Serialize(136256L, Options));
        }
    }
}
