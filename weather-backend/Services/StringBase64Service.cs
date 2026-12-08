using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using weather_backend.Services.Interfaces;

namespace weather_backend.Services
{
    public sealed class StringBase64Service : IStringBase64Service
    {
        public string Encode(string value)
        {
            ArgumentNullException.ThrowIfNull(value);

            var bytesString = Encoding.UTF8.GetBytes(value);
            return Convert.ToBase64String(bytesString);
        }

        public bool TryDecode(string value, [NotNullWhen(true)] out string? decoded)
        {
            ArgumentNullException.ThrowIfNull(value);

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(value);
            }
            catch (FormatException)
            {
                // Malformed input is the caller's mistake, not a server fault.
                decoded = null;
                return false;
            }

            decoded = Encoding.UTF8.GetString(bytes);
            return true;
        }
    }
}
