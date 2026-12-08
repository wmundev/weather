using System.Diagnostics.CodeAnalysis;

namespace weather_backend.Services.Interfaces
{
    public interface IStringBase64Service
    {
        /// <summary>
        /// Encodes the UTF-8 bytes of <paramref name="value"/> as Base64.
        /// </summary>
        string Encode(string value);

        /// <summary>
        /// Decodes Base64 <paramref name="value"/> to a UTF-8 string. Returns false when the input is not valid Base64.
        /// </summary>
        bool TryDecode(string value, [NotNullWhen(true)] out string? decoded);
    }
}
