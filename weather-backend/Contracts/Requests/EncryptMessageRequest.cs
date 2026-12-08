using Microsoft.AspNetCore.Mvc;

namespace weather_backend.Contracts.Requests
{
    public record EncryptMessageRequest
    {
        [FromQuery] public required string Message { get; init; }
    }
}
