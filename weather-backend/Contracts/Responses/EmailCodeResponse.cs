namespace weather_backend.Contracts.Responses
{
    /// <summary>
    /// The email code as returned by <c>GET /api/email/code</c>.
    /// </summary>
    public sealed record EmailCodeResponse
    {
        public required int Id { get; init; }
        public string? Code { get; init; }
        public string? Email { get; init; }
    }
}
