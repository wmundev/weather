using System;
using System.Threading;
using System.Threading.Tasks;
using ConfigCat.Client;
using Microsoft.AspNetCore.Mvc;
using weather_backend.Services.Interfaces;

namespace weather_backend.Controllers
{
    [ApiController]
    [Route("api/prime-number")]
    public class PrimeNumberController : ControllerBase
    {
        private readonly IConfigCatClient _configCatClient;
        private readonly IPrimeNumberService _primeNumberService;

        public PrimeNumberController(IConfigCatClient configCatClient, IPrimeNumberService primeNumberService)
        {
            _configCatClient = configCatClient ?? throw new ArgumentNullException(nameof(configCatClient));
            _primeNumberService = primeNumberService ?? throw new ArgumentNullException(nameof(primeNumberService));
        }

        /// <summary>
        /// Determines if the provided number is a prime number.
        /// </summary>
        /// <param name="number">The number to check for primality.</param>
        /// <param name="cancellationToken">Cancelled when the caller disconnects; abandons a pending flag fetch.</param>
        /// <returns>
        /// An <see cref="IActionResult"/> containing <c>true</c> if the number is prime, <c>false</c> otherwise.
        /// </returns>
        /// <response code="200">Returns the primality result.</response>
        /// <response code="400">Returns an error message if the feature is not enabled.</response>
        [HttpGet]
        [ProducesResponseType(typeof(bool), 200)]
        [ProducesResponseType(typeof(string), 400)]
        public async Task<IActionResult> Get([FromQuery(Name = "number")] int number, CancellationToken cancellationToken)
        {
            var isMyAwesomeFeatureEnabled = await _configCatClient.GetValueAsync("primenumber", false, cancellationToken: cancellationToken);
            if (!isMyAwesomeFeatureEnabled)
            {
                return BadRequest("Not enabled");
            }

            return Ok(_primeNumberService.IsPrime(number));
        }

        /// <summary>
        /// Iterates over a list of random integers to find the maximum value.
        /// </summary>
        /// <returns>
        /// An <see cref="IActionResult"/> containing the maximum value found in the list.
        /// </returns>
        /// <response code="200">Returns the maximum value.</response>
        [HttpGet("haha")]
        [ProducesResponseType(typeof(int), 200)]
        public IActionResult FastestIteratingOverList()
        {
            return Ok(_primeNumberService.FindMaxOfSeededRandomList());
        }
    }
}
