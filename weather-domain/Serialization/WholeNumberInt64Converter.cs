using System.Text.Json;
using System.Text.Json.Serialization;

namespace weather_domain.Serialization
{
    /// <summary>
    /// Reads a <see cref="long"/> from a JSON number that may be written with a fractional part, such as
    /// <c>136256.0</c>, as long as that part is zero. The OpenWeatherMap city list contains ids in that form,
    /// which the default converter rejects. A genuinely fractional or out-of-range value still fails.
    /// </summary>
    public sealed class WholeNumberInt64Converter : JsonConverter<long>
    {
        public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.Number)
            {
                throw new JsonException($"Expected a JSON number for a {nameof(Int64)} value but found {reader.TokenType}.");
            }

            if (reader.TryGetInt64(out var value))
            {
                return value;
            }

            // decimal, not double: it holds every Int64 exactly, so a large id is not rounded on the way through.
            if (reader.TryGetDecimal(out var number) && decimal.Truncate(number) == number &&
                number >= long.MinValue && number <= long.MaxValue)
            {
                return decimal.ToInt64(number);
            }

            throw new JsonException($"The JSON number is not a whole {nameof(Int64)} value.");
        }

        public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value);
        }
    }
}
