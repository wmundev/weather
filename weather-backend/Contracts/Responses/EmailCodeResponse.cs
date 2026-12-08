using System;
using weather_repository.Entities;

namespace weather_backend.Contracts.Responses
{
    /// <summary>
    /// The stored email code as returned by <c>GET /api/email/code</c>. Serialises to the same shape the
    /// DynamoDB row did (<c>id</c>, <c>code</c>, <c>email</c>).
    /// </summary>
    public sealed record EmailCodeResponse
    {
        public required int Id { get; init; }
        public string? Code { get; init; }
        public string? Email { get; init; }

        public static EmailCodeResponse From(EmailCodeEntity entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new EmailCodeResponse { Id = entity.Id, Code = entity.Code, Email = entity.Email };
        }
    }
}
