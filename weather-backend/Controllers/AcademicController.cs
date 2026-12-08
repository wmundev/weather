using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using weather_backend.Contracts.Responses;
using weather_backend.Http;
using weather_backend.Services.Interfaces;

namespace weather_backend.Controllers
{
    [ApiController]
    public class AcademicController : ControllerBase
    {
        private readonly IAcademicService? _academicService;

        /// <param name="academicService">
        /// Null when <c>ConnectionStrings:Academic</c> is not configured. Optional so that the API starts
        /// without Postgres; the route answers 503 instead.
        /// </param>
        public AcademicController(IAcademicService? academicService = null)
        {
            _academicService = academicService;
        }

        /// <summary>
        /// Retrieves academic information by the specified ID.
        /// </summary>
        /// <param name="id">The ID of the academic to retrieve information for.</param>
        /// <param name="cancellationToken">The request's abort token.</param>
        /// <returns>The <see cref="AcademicResponse"/> for that academic.</returns>
        /// <response code="200">Returns the academic.</response>
        /// <response code="404">If no academic has that ID.</response>
        /// <response code="503">If the academic database is not configured.</response>
        [HttpGet]
        [Route("/academic")]
        [ProducesResponseType(typeof(AcademicResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<AcademicResponse>> GetAcademicById([FromQuery, Required] int id, CancellationToken cancellationToken)
        {
            if (_academicService is null)
            {
                return ProblemResults.ServiceUnavailable("Academic database is not configured.",
                    "Set ConnectionStrings:Academic to enable this endpoint.");
            }

            var academic = await _academicService.GetAcademicByIdAsync(id, cancellationToken);
            if (academic is null)
            {
                return NotFound();
            }

            return Ok(AcademicResponse.From(academic));
        }
    }
}
