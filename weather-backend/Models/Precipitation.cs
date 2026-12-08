using System.Text.Json.Serialization;

namespace weather_backend.Models
{
    /// <summary>
    /// Rain or snow volume, in millimetres, for the last one and three hours. OpenWeatherMap uses the same shape
    /// for both, so one type serves the "rain" and "snow" fields.
    /// </summary>
    public class Precipitation
    {
        [JsonPropertyName("1h")] public double? OneHour { get; set; }

        [JsonPropertyName("3h")] public double? ThreeHours { get; set; }
    }
}
