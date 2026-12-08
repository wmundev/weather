using Microsoft.AspNetCore.Mvc;
using weather_backend.Http;
using Xunit;

namespace weather_test.Http
{
    public class ProblemResultsTest
    {
        [Fact]
        public void Create_WhenGivenAStatus_ShouldUseItForTheStatusLineAndTheBody()
        {
            var result = ProblemResults.Create(404, "Not found.", "No such thing.");

            Assert.Equal(404, result.StatusCode);
            var problem = Assert.IsType<ProblemDetails>(result.Value);
            Assert.Equal(404, problem.Status);
            Assert.Equal("Not found.", problem.Title);
            Assert.Equal("No such thing.", problem.Detail);
        }

        [Fact]
        public void ServiceUnavailable_WhenCalled_ShouldReturnA503ProblemDetails()
        {
            var result = ProblemResults.ServiceUnavailable("Redis is not configured.", "Set Redis:ConnectionString.");

            Assert.Equal(503, result.StatusCode);
            var problem = Assert.IsType<ProblemDetails>(result.Value);
            Assert.Equal(503, problem.Status);
            Assert.Equal("Redis is not configured.", problem.Title);
            Assert.Equal("Set Redis:ConnectionString.", problem.Detail);
        }

        [Fact]
        public void BadGateway_WhenCalled_ShouldReturnA502ProblemDetails()
        {
            var result = ProblemResults.BadGateway("Upstream failed.", "The weather provider returned an error.");

            Assert.Equal(502, result.StatusCode);
            var problem = Assert.IsType<ProblemDetails>(result.Value);
            Assert.Equal(502, problem.Status);
            Assert.Equal("Upstream failed.", problem.Title);
            Assert.Equal("The weather provider returned an error.", problem.Detail);
        }
    }
}
