using weather_backend.Contracts.Responses;
using weather_backend.Services.Interfaces;

namespace weather_backend.Services
{
    public sealed class EmailCodeService : IEmailCodeService
    {
        // A made-up value until there is a store to read from. example.com is reserved, so it is nobody's address.
        private static readonly EmailCodeResponse Placeholder = new() { Id = 1, Code = "482913", Email = "placeholder@example.com" };

        public EmailCodeResponse GetEmailCode()
        {
            return Placeholder;
        }
    }
}
