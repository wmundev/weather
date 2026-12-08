using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace weather_backend.Http
{
    /// <summary>
    /// Builds the <see cref="ProblemDetails"/> responses that controllers and filters return for failures they
    /// map themselves, so every hand-built error body has the same shape: <c>status</c>, <c>title</c> and
    /// <c>detail</c>, with the status line and the body's <c>status</c> always agreeing.
    /// </summary>
    /// <remarks>
    /// Never pass exception text as <paramref name="detail"/>: it names configuration keys and can carry request
    /// URLs, and the OpenWeatherMap key travels in the query string.
    /// </remarks>
    public static class ProblemResults
    {
        /// <summary>A <see cref="ProblemDetails"/> response with the given status.</summary>
        public static ObjectResult Create(int status, string title, string detail)
        {
            return new ObjectResult(new ProblemDetails { Status = status, Title = title, Detail = detail }) { StatusCode = status };
        }

        /// <summary>
        /// A 503: a dependency is not configured, or the resilience pipeline gave up on it (timeout or open
        /// circuit). Not the caller's fault, and worth retrying.
        /// </summary>
        public static ObjectResult ServiceUnavailable(string title, string detail)
        {
            return Create(StatusCodes.Status503ServiceUnavailable, title, detail);
        }

        /// <summary>
        /// A 502: an upstream service was reached, or tried, and failed in a way that is not the caller's fault.
        /// </summary>
        public static ObjectResult BadGateway(string title, string detail)
        {
            return Create(StatusCodes.Status502BadGateway, title, detail);
        }
    }
}
