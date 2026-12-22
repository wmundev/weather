using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using TestShared;
using weather_backend.HostedService;
using Xunit;

namespace weather_test.HostedService
{
    public sealed class CityListDownloadServiceTest : IDisposable
    {
        private const string CityList = """[{"id":1,"name":"Yunta","state":"","country":"AU","coord":{"lon":139.5,"lat":-32.5}}]""";

        private const string DownloadUrl = "https://city-list.test/city.list.json.gz";

        private readonly string _directory = Directory.CreateTempSubdirectory("city-list-").FullName;
        private readonly RecordingLogger<CityListDownloadService> _logger = new();

        private string CityListPath => Path.Combine(_directory, "Assets", "city.list.json");

        public void Dispose()
        {
            Directory.Delete(_directory, recursive: true);
        }

        [Fact]
        public async Task ExecuteAsync_WhenTheFileIsMissing_ShouldDownloadIt()
        {
            var handler = new StubHandler(HttpStatusCode.OK, Gzip(CityList));

            await Run(handler);

            Assert.Equal(1, handler.Requests);
            Assert.Equal(CityList, await File.ReadAllTextAsync(CityListPath));
            Assert.Single(Directory.GetFiles(Path.GetDirectoryName(CityListPath)!));
        }

        [Fact]
        public async Task ExecuteAsync_WhenTheFileExists_ShouldLeaveItAlone()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CityListPath)!);
            await File.WriteAllTextAsync(CityListPath, "existing");
            var handler = new StubHandler(HttpStatusCode.OK, Gzip(CityList));

            await Run(handler);

            Assert.Equal(0, handler.Requests);
            Assert.Equal("existing", await File.ReadAllTextAsync(CityListPath));
        }

        [Fact]
        public async Task ExecuteAsync_WhenNotInDevelopment_ShouldNotDownload()
        {
            var handler = new StubHandler(HttpStatusCode.OK, Gzip(CityList));

            await Run(handler, Environments.Production);

            Assert.Equal(0, handler.Requests);
            Assert.False(File.Exists(CityListPath));
        }

        [Theory]
        [InlineData(HttpStatusCode.NotFound, CityList)]
        [InlineData(HttpStatusCode.OK, "[]")]
        [InlineData(HttpStatusCode.OK, "<html>")]
        [InlineData(HttpStatusCode.OK, """[{"id":1}]""")]
        public async Task ExecuteAsync_WhenTheDownloadIsNotUsable_ShouldWarnAndNotInstallIt(HttpStatusCode status, string content)
        {
            await Run(new StubHandler(status, Gzip(content)));

            Assert.False(File.Exists(CityListPath));
            Assert.Contains(_logger.Messages, message => message.Contains("Could not download the city list", StringComparison.Ordinal));
        }

        [Fact]
        public async Task ExecuteAsync_WhenNoDownloadUrlIsConfigured_ShouldWarnAndNotDownload()
        {
            var handler = new StubHandler(HttpStatusCode.OK, Gzip(CityList));

            await Run(handler, downloadUrl: null);

            Assert.Equal(0, handler.Requests);
            Assert.False(File.Exists(CityListPath));
            Assert.Contains(_logger.Messages, message => message.Contains("CityList:DownloadUrl is not set", StringComparison.Ordinal));
        }

        private async Task Run(HttpMessageHandler handler, string? environmentName = null, string? downloadUrl = DownloadUrl)
        {
            var environment = Substitute.For<IHostEnvironment>();
            environment.EnvironmentName.Returns(environmentName ?? Environments.Development);
            var httpClientFactory = Substitute.For<IHttpClientFactory>();
            httpClientFactory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler));

            using var sut = new CityListDownloadService(environment, httpClientFactory, _logger, downloadUrl, CityListPath);
            await sut.StartAsync(CancellationToken.None);
            // Faults if an exception escaped, which would stop the real host.
            await sut.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));
        }

        private static byte[] Gzip(string content)
        {
            using var buffer = new MemoryStream();
            using (var gzip = new GZipStream(buffer, CompressionMode.Compress))
            {
                gzip.Write(Encoding.UTF8.GetBytes(content));
            }

            return buffer.ToArray();
        }

        private sealed class StubHandler(HttpStatusCode status, byte[] body) : HttpMessageHandler
        {
            public int Requests { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests++;
                return Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent(body) });
            }
        }
    }
}
