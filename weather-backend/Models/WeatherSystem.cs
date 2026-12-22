using System.Text.Json.Serialization;

namespace weather_backend.Models
{
    public class WeatherSystem
    {
        [JsonPropertyName("type")] public int Type { get; set; }
        [JsonPropertyName("id")] public int Id { get; set; }

        /// <summary>Null for a location outside any country, such as open ocean: OpenWeatherMap leaves the field out.</summary>
        [JsonPropertyName("country")] public string? Country { get; set; }

        [JsonPropertyName("sunrise")] public required long Sunrise { get; set; }
        [JsonPropertyName("sunset")] public required long Sunset { get; set; }
    }
}
