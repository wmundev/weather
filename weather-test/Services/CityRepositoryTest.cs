using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.Model;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TestShared;
using weather_repository.City;
using weather_repository.Entities;
using Xunit;

namespace weather_test.Services
{
    /// <remarks>
    /// <see cref="CityRepository.SaveRecord"/> backs off with a real <see cref="Task.Delay(TimeSpan, CancellationToken)"/>
    /// of 1 s, then 2 s, so the tests that retry wait for real: about 4 s between them.
    /// </remarks>
    public class CityRepositoryTest
    {
        private readonly IDynamoDBContext _dynamoDbContext = Substitute.For<IDynamoDBContext>();
        private readonly RecordingLogger<CityRepository> _logger = new();

        private static DynamoDbCity Melbourne()
        {
            return new DynamoDbCity
            {
                Id = "2158177",
                Name = "Melbourne",
                State = "",
                Country = "AU",
                Coordinate = new DynamoDbCoordinate { Latitude = -37.813999, Longitude = 144.963318 }
            };
        }

        [Fact]
        public void GetAllCitiesFromJsonFile_WhenTheFileIsMissing_ShouldThrowAndLoadItOnceItExists()
        {
            var path = Path.Combine(Path.GetTempPath(), $"city-list-{Guid.NewGuid():N}.json");
            var sut = new CityRepository(_dynamoDbContext, _logger, path);

            Assert.Throws<CityDatasetUnavailableException>(() => sut.GetAllCitiesFromJsonFile());

            try
            {
                File.WriteAllText(path, """[{"id":1,"name":"Yunta","state":"","country":"AU","coord":{"lon":139.5,"lat":-32.5}}]""");

                Assert.Equal("Yunta", Assert.Single(sut.GetAllCitiesFromJsonFile()).Name);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Theory]
        [InlineData("null")]
        [InlineData("<html>")]
        [InlineData("""[{"id":1}]""")]
        public void GetAllCitiesFromJsonFile_WhenTheFileIsNotACityList_ShouldThrow(string content)
        {
            var path = Path.Combine(Path.GetTempPath(), $"city-list-{Guid.NewGuid():N}.json");
            File.WriteAllText(path, content);

            try
            {
                var sut = new CityRepository(_dynamoDbContext, _logger, path);

                Assert.Throws<CityDatasetUnavailableException>(() => sut.GetAllCitiesFromJsonFile());
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public async Task SaveRecord_WhenTheFirstAttemptSucceeds_ShouldSaveOnce()
        {
            var city = Melbourne();
            var sut = new CityRepository(_dynamoDbContext, _logger);

            await sut.SaveRecord(city);

            await _dynamoDbContext.Received(1).SaveAsync(city, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task SaveRecord_WhenTheFirstAttemptIsThrottled_ShouldRetryAndSucceed()
        {
            var city = Melbourne();
            var attempts = 0;
            _dynamoDbContext.SaveAsync(city, Arg.Any<CancellationToken>())
                .Returns(_ => ++attempts == 1
                    ? Task.FromException(new ProvisionedThroughputExceededException("throttled"))
                    : Task.CompletedTask);
            var sut = new CityRepository(_dynamoDbContext, _logger);

            await sut.SaveRecord(city);

            await _dynamoDbContext.Received(2).SaveAsync(city, Arg.Any<CancellationToken>());
            Assert.Contains(_logger.Messages, message => message.Contains("Melbourne", StringComparison.Ordinal));
        }

        [Fact]
        public async Task SaveRecord_WhenEveryAttemptIsThrottled_ShouldThrowAfterThreeAttempts()
        {
            var city = Melbourne();
            _dynamoDbContext.SaveAsync(city, Arg.Any<CancellationToken>())
                .ThrowsAsync(new ProvisionedThroughputExceededException("throttled"));
            var sut = new CityRepository(_dynamoDbContext, _logger);

            // Throttling on the final attempt propagates, so a caller cannot mistake an unsaved record for a saved one.
            await Assert.ThrowsAsync<ProvisionedThroughputExceededException>(() => sut.SaveRecord(city));

            await _dynamoDbContext.Received(3).SaveAsync(city, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task SaveRecord_WhenAnotherAwsErrorOccurs_ShouldThrowWithoutRetrying()
        {
            var city = Melbourne();
            _dynamoDbContext.SaveAsync(city, Arg.Any<CancellationToken>())
                .ThrowsAsync(new AmazonDynamoDBException("access denied"));
            var sut = new CityRepository(_dynamoDbContext, _logger);

            await Assert.ThrowsAsync<AmazonDynamoDBException>(() => sut.SaveRecord(city));

            await _dynamoDbContext.Received(1).SaveAsync(city, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task SaveRecord_WhenCancelledDuringTheBackoff_ShouldStopRetrying()
        {
            var city = Melbourne();
            using var cancellation = new CancellationTokenSource();
            _dynamoDbContext.SaveAsync(city, Arg.Any<CancellationToken>())
                .Returns(_ =>
                {
                    // Cancelled before the backoff starts, so the delay ends at once instead of after 1 s.
                    cancellation.Cancel();
                    return Task.FromException(new ProvisionedThroughputExceededException("throttled"));
                });
            var sut = new CityRepository(_dynamoDbContext, _logger);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.SaveRecord(city, cancellation.Token));

            await _dynamoDbContext.Received(1).SaveAsync(city, Arg.Any<CancellationToken>());
        }
    }
}
