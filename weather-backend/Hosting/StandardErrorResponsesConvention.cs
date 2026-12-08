using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace weather_backend.Hosting
{
    /// <summary>
    /// Declares the two failures every action can produce regardless of what it does: <c>429</c> from the rate
    /// limiter and <c>500</c> from <c>GlobalExceptionHandler</c>, both as <see cref="ProblemDetails"/>.
    /// </summary>
    /// <remarks>
    /// Replaces the identical class-level <c>[ProducesResponseType]</c> pair that used to be copied onto every
    /// controller. The attributes are added to each controller's filters - exactly where the class-level
    /// attributes used to land - so ApiExplorer, and with it Swashbuckle and <c>api.yaml</c>, sees the same
    /// metadata in the same order. Actions still declare their own outcomes; they should not repeat these two.
    /// </remarks>
    public sealed class StandardErrorResponsesConvention : IControllerModelConvention
    {
        public void Apply(ControllerModel controller)
        {
            controller.Filters.Insert(0, new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests));
            controller.Filters.Insert(1, new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status500InternalServerError));
        }
    }
}
