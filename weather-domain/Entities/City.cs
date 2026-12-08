using System.Text.Json.Serialization;
using weather_domain.Serialization;

namespace weather_domain.Entities
{
    public class City
    {
        // The bundled city list writes a few ids as "136256.0", hence the tolerant converter.
        [JsonPropertyName("id")]
        [JsonConverter(typeof(WholeNumberInt64Converter))]
        public required long Id { get; init; }
        [JsonPropertyName("name")] public required string Name { get; init; }
        [JsonPropertyName("state")] public required string State { get; init; }
        [JsonPropertyName("country")] public required string Country { get; init; }
        [JsonPropertyName("coord")] public required Coordinate Coordinate { get; init; }
    }
}
