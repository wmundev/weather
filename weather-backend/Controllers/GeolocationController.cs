using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using Polly.Timeout;
using weather_backend.Http;
using weather_backend.Services.Interfaces;

namespace weather_backend.Controllers
{
    [ApiController]
    [Route("geolocation")]
    public class GeolocationController : ControllerBase
    {
        private readonly IGeolocationService _geolocationService;
        private readonly ILogger<GeolocationController> _logger;

        public GeolocationController(IGeolocationService geolocationService, ILogger<GeolocationController> logger)
        {
            _geolocationService = geolocationService ?? throw new ArgumentNullException(nameof(geolocationService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Retrieves the IP address of the client.
        /// </summary>
        /// <returns>
        /// An <see cref="ActionResult{String}"/> containing the client's IP address as a string.
        /// </returns>
        /// <response code="200">Returns the caller's IP address, or an empty string when it is not available.</response>
        [HttpGet]
        [Route("ipaddress")]
        [ProducesResponseType(typeof(string), 200)]
        public ActionResult<string> GetIpAddress()
        {
            return _geolocationService.GetIpAddress();
        }

        /// <summary>
        /// Retrieves the geolocation information of the client.
        /// </summary>
        /// <param name="cancellationToken">Cancelled when the caller disconnects.</param>
        /// <returns>
        /// A <see cref="Task{ActionResult{String}}"/> representing the asynchronous operation,
        /// containing the client's geolocation information as a string.
        /// </returns>
        /// <response code="200">Returns the caller's location as reported by the lookup service.</response>
        /// <response code="400">If the caller's IP address is not available.</response>
        /// <response code="502">If the upstream geolocation service could not be reached or returned an error.</response>
        /// <response code="503">If the upstream geolocation service timed out or its circuit breaker is open.</response>
        [HttpGet]
        [Route("location")]
        [ProducesResponseType(typeof(string), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<string>> GetLocation(CancellationToken cancellationToken)
        {
            string? location;
            try
            {
                location = await _geolocationService.GetLocation(cancellationToken);
            }
            // The resilience pipeline gives up on its own terms - a slow upstream or a tripped circuit breaker -
            // rather than with a status code. Neither is the caller's fault, and both are worth retrying.
            catch (Exception ex) when (ex is TimeoutRejectedException or BrokenCircuitException)
            {
                _logger.LogError(ex, "Geolocation provider unavailable");
                return ProblemResults.ServiceUnavailable("Geolocation provider unavailable.",
                    "The upstream geolocation service did not respond in time. Please retry shortly.");
            }
            catch (HttpRequestException ex)
            {
                // Logged, never returned: the exception text carries the request URL, which holds the caller's IP.
                _logger.LogError(ex, "Geolocation lookup failed with {UpstreamStatus}", ex.StatusCode);
                return ProblemResults.BadGateway("Geolocation provider error.",
                    "The upstream geolocation service could not be reached or returned an error. Please retry shortly.");
            }

            if (location is null)
            {
                return BadRequest(new ProblemDetails { Title = "Unknown client IP address", Detail = "The remote IP address of this request is not available." });
            }

            return Ok(location);
        }
    }
}
