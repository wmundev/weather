using System.Globalization;
using System.Text.Json;
using weather_domain.Entities;
using weather_repository.Extensions;
using Xunit;

namespace weather_test.Services
{
    public sealed class CityDeserializationTest
    {
        private static string CityJson(string id)
        {
            return $$$"""{"id":{{{id}}},"name":"Dezful","state":"","country":"IR","coord":{"lon":48.40581,"lat":32.38114}}""";
        }

        [Theory]
        [InlineData("136256", 136256)]
        [InlineData("136256.0", 136256)]
        [InlineData("1.36256e5", 136256)]
        [InlineData("9007199254740993", 9007199254740993)]
        public void Deserialize_WhenTheIdIsAWholeNumber_ShouldReadItAsLong(string jsonId, long expected)
        {
            var city = JsonSerializer.Deserialize<City>(CityJson(jsonId));

            Assert.NotNull(city);
            Assert.Equal(expected, city.Id);
        }

        [Theory]
        [InlineData("136256.5")]
        [InlineData("\"136256\"")]
        [InlineData("1e30")]
        public void Deserialize_WhenTheIdIsNotAWholeInt64_ShouldThrowJsonException(string jsonId)
        {
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<City>(CityJson(jsonId)));
        }

        [Fact]
        public void Serialize_WhenTheIdWasReadWithAFraction_ShouldWriteAWholeNumber()
        {
            var city = JsonSerializer.Deserialize<City>(CityJson("136256.0"));

            Assert.Equal(CityJson("136256"), JsonSerializer.Serialize(city));
        }

        [Fact]
        public void ToDynamoDbCity_WhenTheIdIsLong_ShouldStoreTheSameStringAsTheDoubleIdDid()
        {
            var city = JsonSerializer.Deserialize<City>(CityJson("136256.0"));

            var stored = city!.ToDynamoDbCity();

            // Items already in DynamoDB were written from a double id; the string must not change shape.
            Assert.Equal(136256d.ToString(CultureInfo.InvariantCulture), stored.Id);
            Assert.Equal("136256", stored.Id);
        }
    }
}
