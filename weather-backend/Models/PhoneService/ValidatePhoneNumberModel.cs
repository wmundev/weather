using PhoneNumbers;

namespace weather_backend.Models.PhoneService
{
    public class ValidatePhoneNumberModel
    {
        /// <summary>The international calling code, such as 61 for Australia.</summary>
        public int CountryCode { get; init; }
        public bool PossibleNumber { get; init; }
        public PhoneNumberType NumberType { get; init; }
    }
}
