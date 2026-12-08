using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PhoneNumbers;
using weather_backend.Models.PhoneService;
using weather_backend.Services.Interfaces;

namespace weather_backend.Controllers
{
    [ApiController]
    [Route("phone-number")]
    public class PhoneNumberController : ControllerBase
    {
        private readonly IPhoneService _phoneService;

        public PhoneNumberController(IPhoneService phoneService)
        {
            _phoneService = phoneService ?? throw new ArgumentNullException(nameof(phoneService));
        }

        /// <summary>
        /// Validates the provided phone number.
        /// </summary>
        /// <param name="phone">The phone number to validate.</param>
        /// <returns>
        /// An <see cref="IActionResult"/> containing the validation result if successful,
        /// or a <see cref="ProblemDetails"/> if the validation fails.
        /// </returns>
        /// <response code="200">Returns the validation result.</response>
        /// <response code="400">If the phone number cannot be parsed; the <c>errorType</c> extension names the parser's reason.</response>
        [HttpGet]
        [Route("phone")]
        [ProducesResponseType(typeof(ValidatePhoneNumberModel), 200)]
        [ProducesResponseType(typeof(ProblemDetails), 400)]
        public IActionResult ValidatePhoneNumber([FromQuery(Name = "phone")] string phone)
        {
            try
            {
                var validationResult = _phoneService.ValidatePhoneNumber(phone);
                return Ok(validationResult);
            }
            // Only the parser's own rejection is the caller's fault. Its reason is returned as the
            // ErrorType enum name rather than the exception text. Anything else is a server fault and
            // goes to GlobalExceptionHandler, which does not echo exception text back.
            catch (NumberParseException e)
            {
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Invalid phone number.",
                    Detail = "The phone number could not be parsed."
                };
                problem.Extensions["errorType"] = e.ErrorType.ToString();
                return BadRequest(problem);
            }
        }
    }
}
