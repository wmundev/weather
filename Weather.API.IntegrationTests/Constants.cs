using System.Text.Json;

namespace Weather.API.IntegrationTests
{
    public static class Constants
    {
        // The API's own instance, so tests deserialise with exactly what the API serialises with, and a field
        // rather than a property that built new options - and threw away System.Text.Json's metadata cache - per access.
        public static readonly JsonSerializerOptions CamelCaseJsonOptions = weather_backend.Constants.CamelCaseJsonOptions;
    }
}
