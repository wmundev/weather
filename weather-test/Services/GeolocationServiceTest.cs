using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using weather_backend.Services;
using weather_test.TestHelpers;
using Xunit;

namespace weather_test.Services
{
    public sealed class GeolocationServiceTest
    {
        private static (GeolocationService sut, RecordingHttpMessageHandler handler) CreateSut(IPAddress? remoteIpAddress,
            HttpStatusCode upstreamStatus = HttpStatusCode.OK)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Connection.RemoteIpAddress = remoteIpAddress;
            var accessor = Substitute.For<IHttpContextAccessor>();
            accessor.HttpContext.Returns(httpContext);

            var handler = new RecordingHttpMessageHandler("""{"city":"Melbourne"}""", upstreamStatus);
            return (new GeolocationService(new HttpClient(handler), accessor), handler);
        }

        [Fact]
        public void GetIpAddress_WhenTheRemoteAddressIsKnown_ShouldReturnIt()
        {
            var (sut, _) = CreateSut(IPAddress.Parse("203.0.113.7"));

            Assert.Equal("203.0.113.7", sut.GetIpAddress());
        }

        [Fact]
        public void GetIpAddress_WhenTheRemoteAddressIsUnknown_ShouldReturnAnEmptyString()
        {
            var (sut, _) = CreateSut(null);

            Assert.Equal("", sut.GetIpAddress());
        }

        [Fact]
        public async Task GetLocation_WhenTheRemoteAddressIsKnown_ShouldQueryTheLookupServiceForIt()
        {
            var (sut, handler) = CreateSut(IPAddress.Parse("203.0.113.7"));

            var result = await sut.GetLocation();

            Assert.Equal("""{"city":"Melbourne"}""", result);
            Assert.Equal("http://ip-api.com/json/203.0.113.7", handler.LastRequest.ToString());
        }

        [Fact]
        public async Task GetLocation_WhenTheRemoteAddressIsUnknown_ShouldReturnNullWithoutCallingUpstream()
        {
            var (sut, handler) = CreateSut(null);

            var result = await sut.GetLocation();

            Assert.Null(result);
            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task GetLocation_WhenTheUpstreamFails_ShouldThrowHttpRequestException()
        {
            var (sut, _) = CreateSut(IPAddress.Parse("203.0.113.7"), HttpStatusCode.ServiceUnavailable);

            await Assert.ThrowsAsync<HttpRequestException>(() => sut.GetLocation());
        }

        [Fact]
        public async Task GetLocation_WhenCancelled_ShouldThrowOperationCanceled()
        {
            var (sut, _) = CreateSut(IPAddress.Parse("203.0.113.7"));
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.GetLocation(cancellation.Token));
        }
    }
}
