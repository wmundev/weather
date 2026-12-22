using System.Text.Json;
using weather_backend.Models;
using Xunit;

namespace weather_test.Services
{
    /// <summary>
    /// The weather models are both the shape OpenWeatherMap sends and the shape this API returns, so a C#
    /// property rename must never change the JSON names. These tests pin the wire format.
    /// </summary>
    public sealed class WeatherDataSerializationTest
    {
        /// <summary>
        /// An OpenWeatherMap response with every optional field present, so each model property is exercised.
        /// Its field order matches the model's declaration order, so a faithful round trip reproduces it exactly.
        /// </summary>
        private const string FullUpstreamResponse = """
            {"coord":{"lon":144.9442,"lat":-37.8131},"weather":[{"id":803,"main":"Clouds","description":"broken clouds","icon":"04n"}],"base":"stations","main":{"temp":290.78,"feels_like":287.93,"temp_min":289.82,"temp_max":291.48,"pressure":1011,"humidity":77,"sea_level":1012,"grnd_level":1005},"visibility":10000,"wind":{"speed":5.66,"deg":180,"gust":9.1},"clouds":{"all":75},"rain":{"1h":1.25,"3h":2.5},"snow":{"1h":0.5,"3h":0.75},"dt":1613905075,"sys":{"type":1,"id":9548,"country":"AU","sunrise":1613850973,"sunset":1613898712},"timezone":39600,"id":7839805,"name":"Melbourne","cod":200}
            """;

        /// <summary>
        /// 2038-01-19T03:14:08Z, one second past the last instant an Int32 Unix timestamp can hold.
        /// </summary>
        private const long PastInt32Timestamp = (long)int.MaxValue + 1;

        [Fact]
        public void Serialize_WhenRoundTrippedWithTheMvcOptions_ShouldKeepTheWireFormat()
        {
            var weatherData = JsonSerializer.Deserialize<WeatherData>(FullUpstreamResponse, JsonSerializerOptions.Default);

            // MVC writes responses with the web defaults (camelCase); HybridCache uses the plain defaults.
            // Both must produce the upstream field names, not ones derived from the C# property names.
            Assert.Equal(FullUpstreamResponse, JsonSerializer.Serialize(weatherData, JsonSerializerOptions.Web));
            Assert.Equal(FullUpstreamResponse, JsonSerializer.Serialize(weatherData, JsonSerializerOptions.Default));
        }

        [Fact]
        public void Deserialize_WhenRainAndSnowArePresent_ShouldBindBothToPrecipitation()
        {
            var weatherData = JsonSerializer.Deserialize<WeatherData>(FullUpstreamResponse, JsonSerializerOptions.Default);

            Assert.NotNull(weatherData);
            Assert.Equal(1.25, weatherData.Rain?.OneHour);
            Assert.Equal(2.5, weatherData.Rain?.ThreeHours);
            Assert.Equal(0.5, weatherData.Snow?.OneHour);
            Assert.Equal(0.75, weatherData.Snow?.ThreeHours);
        }

        [Fact]
        public void Deserialize_WhenTheLocationIsInNoCountry_ShouldLeaveCountryNull()
        {
            // OpenWeatherMap leaves sys.country out for coordinates in open ocean.
            var json = FullUpstreamResponse.Replace("\"country\":\"AU\",", "");

            var weatherData = JsonSerializer.Deserialize<WeatherData>(json, JsonSerializerOptions.Default);

            Assert.NotNull(weatherData);
            Assert.Null(weatherData.Sys.Country);
        }

        [Fact]
        public void Deserialize_WhenTimestampsExceedInt32_ShouldRoundTripThemUnchanged()
        {
            var json = FullUpstreamResponse
                .Replace("\"dt\":1613905075", $"\"dt\":{PastInt32Timestamp}")
                .Replace("\"sunrise\":1613850973", $"\"sunrise\":{PastInt32Timestamp + 1}")
                .Replace("\"sunset\":1613898712", $"\"sunset\":{PastInt32Timestamp + 2}");

            var weatherData = JsonSerializer.Deserialize<WeatherData>(json, JsonSerializerOptions.Default);

            Assert.NotNull(weatherData);
            Assert.Equal(PastInt32Timestamp, weatherData.Dt);
            Assert.Equal(PastInt32Timestamp + 1, weatherData.Sys.Sunrise);
            Assert.Equal(PastInt32Timestamp + 2, weatherData.Sys.Sunset);
            Assert.Equal(json, JsonSerializer.Serialize(weatherData, JsonSerializerOptions.Web));
        }
    }
}
