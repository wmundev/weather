using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using weather_backend.Contracts.Responses;
using weather_backend.Services.Interfaces;
using weather_domain.Entities;

namespace weather_backend.Controllers
{
    [ApiController]
    [Route("city")]
    public class CityController(ICityList cityList) : ControllerBase
    {
        private readonly ICityList _cityList = cityList ?? throw new ArgumentNullException(nameof(cityList));

        /// <summary>
        /// Retrieves a list of cities in Australia, limited by the specified number of cities.
        /// </summary>
        /// <param name="numberOfCities">The maximum number of cities to return. Defaults to 100. Must be between 1 and 500.</param>
        /// <returns>
        /// An <see cref="ActionResult"/> containing an <see cref="IEnumerable{City}"/> of cities in Australia.
        /// </returns>
        /// <response code="200">Returns up to <paramref name="numberOfCities"/> Australian cities.</response>
        /// <response code="400">If <c>num</c> is outside 1-500 or not an integer; the body is a <see cref="ValidationProblemDetails"/>.</response>
        [HttpGet]
        [Route("all")]
        [ProducesResponseType(400, Type = typeof(ValidationProblemDetails))]
        [ProducesResponseType(200, Type = typeof(IEnumerable<City>))]
        public ActionResult<IEnumerable<City>> GetCities([FromQuery(Name = "num"), Range(1, 500, ErrorMessage = "num must be between 1 and 500.")] int numberOfCities = 100)
        {
            // [ApiController] rejects an out-of-range num with a 400 ValidationProblemDetails before this runs.
            var allCitiesInAustralia = _cityList.GetAllCitiesInAustralia().Take(numberOfCities);
            return Ok(allCitiesInAustralia);
        }

        // [HttpGet]
        // [Route("/populate")]
        // public async Task<ActionResult<int>> PopulateDynamoDbDatabase()
        // {
        //     await _cityList.PopulateDynamoDbDatabase();
        //     return Ok(1);
        // }

        /// <summary>
        /// Retrieves information about a specific city by its name.
        /// </summary>
        /// <param name="name">The name of the city to retrieve information for.</param>
        /// <param name="cancellationToken">Cancelled when the caller disconnects.</param>
        /// <returns>
        /// An <see cref="ActionResult"/> containing the <see cref="CityResponse"/> information.
        /// Returns a <see cref="NotFoundResult"/> if the city is not found.
        /// </returns>
        /// <response code="200">Returns the stored city.</response>
        /// <response code="404">If no stored city has exactly that name (the match is case-sensitive).</response>
        [HttpGet]
        [Route("{name}")]
        [ProducesResponseType(typeof(CityResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CityResponse>> GetCityInformation([FromRoute] string name, CancellationToken cancellationToken)
        {
            var city = await _cityList.GetCityInfo(name, cancellationToken);
            if (city is null)
            {
                return NotFound();
            }

            return Ok(CityResponse.From(city));
        }
    }
}
