using System.Text.Json.Serialization;

namespace weather_backend.Models
{
    public class WeatherSystem
    {
        [JsonPropertyName("type")] public int Type { get; set; }
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("country")] public required string Country { get; set; }
        [JsonPropertyName("sunrise")] public required long Sunrise { get; set; }
        [JsonPropertyName("sunset")] public required long Sunset { get; set; }
    }
}
