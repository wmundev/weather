using System.Text.Json.Serialization;

namespace weather_domain.Entities
{
    public class Coordinate
    {
        [JsonPropertyName("lon")]
        public double Longitude { get; init; }

        [JsonPropertyName("lat")]
        public double Latitude { get; init; }
    }
}
