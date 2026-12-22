using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using weather_backend.ActionFilter;
using weather_backend.Contracts.Responses;
using weather_backend.Services.Interfaces;

namespace weather_backend.Controllers
{
    [ApiController]
    [Route("api/email")]
    public class EmailController : ControllerBase
    {
        private readonly IEmailCodeService _emailCodeService;

        public EmailController(IEmailCodeService emailCodeService)
        {
            _emailCodeService = emailCodeService ?? throw new ArgumentNullException(nameof(emailCodeService));
        }

        /// <summary>
        /// Returns a fixed placeholder email code.
        /// </summary>
        /// <remarks>
        /// Requires the <c>X-Api-Key</c> header. The value is only a placeholder for now, but a real one carries a
        /// code and an email address, so the endpoint stays closed to anyone who finds the URL.
        /// </remarks>
        /// <returns>The placeholder <see cref="EmailCodeResponse"/>.</returns>
        /// <response code="200">Returns the placeholder email code.</response>
        /// <response code="401">If the X-Api-Key header is missing or wrong.</response>
        /// <response code="503">If no API key is configured for this endpoint.</response>
        [HttpGet]
        [Route("code")]
        [RequireApiKey("EmailCode:ApiKey")]
        [ProducesResponseType(typeof(EmailCodeResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public ActionResult<EmailCodeResponse> GetEmailCode()
        {
            return Ok(_emailCodeService.GetEmailCode());
        }
    }
}
