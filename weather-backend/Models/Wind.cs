using System.Text.Json.Serialization;

namespace weather_backend.Models
{
    public class Wind
    {
        [JsonPropertyName("speed")] public double Speed { get; set; }

        [JsonPropertyName("deg")] public int Degrees { get; set; }

        [JsonPropertyName("gust")] public double? Gust { get; set; }
    }
}
