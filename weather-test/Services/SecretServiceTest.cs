using System;
using System.Threading;
using System.Threading.Tasks;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Microsoft.Extensions.Internal;
using NSubstitute;
using TestShared;
using weather_backend.Models;
using weather_backend.Services;
using Xunit;

namespace weather_test.Services
{
    public sealed class SecretServiceTest
    {
        private const string ValidSecretsJson = """
            {"OpenWeatherApiKey":"key-123","SMTPUsername":"sender@example.com","SMTPPassword":"hunter2"}
            """;

        private readonly IAmazonSimpleSystemsManagement _ssmClient = Substitute.For<IAmazonSimpleSystemsManagement>();

        private readonly ManualClock _clock = new();

        private SecretService CreateSut()
        {
            return new SecretService(_ssmClient, new SecretMemoryCache(), new RecordingLogger<SecretService>());
        }

        private SecretService CreateSut(SecretMemoryCache memoryCache)
        {
            return new SecretService(_ssmClient, memoryCache, new RecordingLogger<SecretService>());
        }

        private sealed class ManualClock : ISystemClock
        {
            public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        }

        private void SetParameterValue(string? value)
        {
            _ssmClient.GetParameterAsync(Arg.Any<GetParameterRequest>(), Arg.Any<CancellationToken>())
                .Returns(_ => Task.FromResult(new GetParameterResponse { Parameter = new Parameter { Value = value } }));
        }

        [Fact]
        public async Task GetSecrets_WhenTheDocumentIsValid_ShouldReturnEveryValue()
        {
            SetParameterValue(ValidSecretsJson);

            var result = await CreateSut().GetSecrets();

            Assert.Equal("key-123", result.OpenWeatherApiKey);
            Assert.Equal("sender@example.com", result.SMTPUsername);
            Assert.Equal("hunter2", result.SMTPPassword);
        }

        [Fact]
        public async Task GetSecrets_WhenCalledTwice_ShouldReturnTheCachedDocument()
        {
            SetParameterValue(ValidSecretsJson);
            var sut = CreateSut();

            var first = await sut.GetSecrets();
            var second = await sut.GetSecrets();

            Assert.Same(first, second);
            await _ssmClient.Received(1).GetParameterAsync(Arg.Any<GetParameterRequest>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetSecrets_WhenTheDocumentIsJsonNull_ShouldThrowAConfigurationError()
        {
            SetParameterValue("null");

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateSut().GetSecrets());

            Assert.Contains(nameof(AllSecrets), exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task FetchSecret_WhenTheLookupSucceeds_ShouldCacheIt()
        {
            SetParameterValue(ValidSecretsJson);
            var sut = CreateSut();

            await sut.FetchSecret("weather_secrets");
            await sut.FetchSecret("weather_secrets");

            await _ssmClient.Received(1).GetParameterAsync(Arg.Any<GetParameterRequest>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task FetchSecret_WhenTheParameterIsEmpty_ShouldThrow()
        {
            SetParameterValue("");

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateSut().FetchSecret("weather_secrets"));

            Assert.Contains("weather_secrets", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task FetchSecret_WhenTheParameterIsEmpty_ShouldNotCacheTheFailure()
        {
            SetParameterValue(null);
            var sut = CreateSut();

            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.FetchSecret("weather_secrets"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.FetchSecret("weather_secrets"));

            // A cached failure used to keep the empty value for 24 hours, so recovery needed a restart.
            await _ssmClient.Received(2).GetParameterAsync(Arg.Any<GetParameterRequest>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetSecrets_WhenCalled_ShouldCacheOnlyTheParsedDocument()
        {
            SetParameterValue(ValidSecretsJson);
            var memoryCache = new SecretMemoryCache();

            await CreateSut(memoryCache).GetSecrets();

            // The raw string used to be cached alongside the parsed document, holding the secret twice.
            Assert.Equal(1, memoryCache.Cache.Count);
        }

        [Fact]
        public async Task GetSecrets_WhenReadContinuouslyPastTheCacheDuration_ShouldFetchTheRotatedSecret()
        {
            SetParameterValue(ValidSecretsJson);
            var sut = CreateSut(new SecretMemoryCache(_clock));
            await sut.GetSecrets();

            // Read just inside the window over and over: a sliding expiration would be renewed by every read
            // and never let the rotated value through.
            var elapsed = TimeSpan.Zero;
            while (elapsed < SecretService.CacheDuration - TimeSpan.FromMinutes(10))
            {
                elapsed += TimeSpan.FromMinutes(10);
                _clock.UtcNow += TimeSpan.FromMinutes(10);
                Assert.Equal("key-123", (await sut.GetSecrets()).OpenWeatherApiKey);
            }

            SetParameterValue(ValidSecretsJson.Replace("key-123", "key-rotated", StringComparison.Ordinal));
            _clock.UtcNow += TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1);

            var result = await sut.GetSecrets();

            Assert.Equal("key-rotated", result.OpenWeatherApiKey);
            await _ssmClient.Received(2).GetParameterAsync(Arg.Any<GetParameterRequest>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task FetchSecret_WhenTheCacheDurationHasPassed_ShouldFetchAgain()
        {
            SetParameterValue("first");
            var sut = CreateSut(new SecretMemoryCache(_clock));
            await sut.FetchSecret("some_key");

            SetParameterValue("second");
            _clock.UtcNow += SecretService.CacheDuration + TimeSpan.FromSeconds(1);

            Assert.Equal("second", await sut.FetchSecret("some_key"));
        }

        [Fact]
        public async Task GetSecrets_WhenTheDocumentIsIncomplete_ShouldThrowAConfigurationError()
        {
            SetParameterValue("{}");

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateSut().GetSecrets());

            Assert.Contains(nameof(AllSecrets), exception.Message, StringComparison.Ordinal);
        }
    }
}
