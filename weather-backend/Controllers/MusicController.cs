using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace weather_backend.Controllers
{
    [ApiController]
    [Route("api/music")]
    public class MusicController : ControllerBase
    {
        // A made-up value until there is a store to read from.
        private const string PlaceholderSongTitle = "Surrounded";

        /// <summary>
        /// Returns a fixed placeholder song title.
        /// </summary>
        /// <returns>The placeholder song title.</returns>
        /// <response code="200">Returns the placeholder song title.</response>
        [HttpGet]
        [Route("song-title")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        public ActionResult<string> GetSongTitle()
        {
            return Ok(PlaceholderSongTitle);
        }
    }
}
