using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NSubstitute;
using weather_backend;
using weather_backend.Hosting;
using weather_backend.Services;
using weather_domain.Entities;
using weather_repository.City;
using weather_repository.Entities;
using Xunit;

namespace weather_test.Services
{
    public class CityListTest
    {
        private readonly CityList _cityList;
        private readonly ILogger<CityList> _mockLogger;
        private readonly IMemoryCache _mockMemoryCache;
        private readonly ICityRepository _mockCityRepository;

        public CityListTest()
        {
            _mockLogger = Substitute.For<ILogger<CityList>>();

            // A real cache, not a substitute: these tests are about caching behaviour, and a substitute
            // would report a hit or a miss regardless of what was actually stored.
            _mockMemoryCache = new MemoryCache(new MemoryCacheOptions { SizeLimit = WeatherApiServices.SharedMemoryCacheSizeLimitBytes });
            _mockCityRepository = Substitute.For<ICityRepository>();

            _cityList = new CityList(_mockLogger, _mockMemoryCache, _mockCityRepository);
        }


        [Fact]
        public void GetAllCitiesInAustralia_WhenTheDatasetHasAnAustralianCity_ShouldReturnIt()
        {
            _mockCityRepository.GetAllCitiesFromJsonFile().Returns(new List<City>
            {
                new()
                {
                    Id = 2057192,
                    Name = "Yunta",
                    State = "",
                    Country = "AU",
                    Coordinate = new Coordinate {Latitude = -32.583328, Longitude = 139.550003}
                }
            });

            var result = _cityList.GetAllCitiesInAustralia();

            var resultSerialised = JsonSerializer.Serialize(result.First());
            var expectedSerialised =
                JsonSerializer.Serialize(
                    new City
                    {
                        Id = 2057192,
                        Name = "Yunta",
                        State = "",
                        Country = "AU",
                        Coordinate = new Coordinate { Latitude = -32.583328, Longitude = 139.550003 }
                    });
            Assert.Equal(resultSerialised, expectedSerialised);
        }

        [Fact]
        public async Task GetCityInfo_WhenTheCityIsFound_ShouldCacheIt()
        {
            var melbourne = new DynamoDbCity
            {
                Id = "7839805",
                Name = "Melbourne",
                State = "",
                Country = "AU",
                Coordinate = new DynamoDbCoordinate { Latitude = -37.8136, Longitude = 144.9631 }
            };
            _mockCityRepository.GetCity("Melbourne").Returns(melbourne);

            var first = await _cityList.GetCityInfo("Melbourne");
            var second = await _cityList.GetCityInfo("Melbourne");

            Assert.Equal("Melbourne", first?.Name);
            Assert.Equal("Melbourne", second?.Name);
            await _mockCityRepository.Received(1).GetCity("Melbourne");
        }

        [Fact]
        public async Task GetCityInfo_WhenTheCityIsUnknown_ShouldNotStoreACacheEntry()
        {
            _mockCityRepository.GetCity("NotACity").Returns((DynamoDbCity?)null);

            var result = await _cityList.GetCityInfo("NotACity");

            Assert.Null(result);
            // Unknown names come straight from the route, so caching them would let arbitrary input
            // fill the shared cache.
            Assert.False(_mockMemoryCache.TryGetValue("city:NotACity", out _));
        }

        [Fact]
        public async Task GetCityInfo_WhenGivenACancellationToken_ShouldPassItToTheRepository()
        {
            using var cancellation = new CancellationTokenSource();

            await _cityList.GetCityInfo("Melbourne", cancellation.Token);

            await _mockCityRepository.Received(1).GetCity("Melbourne", cancellation.Token);
        }

        [Fact]
        public async Task PopulateDynamoDbDatabase_WhenGivenACancellationToken_ShouldPassItToEverySave()
        {
            _mockCityRepository.GetAllCitiesFromJsonFile().Returns(new List<City>
            {
                new()
                {
                    Id = 2057192,
                    Name = "Yunta",
                    State = "",
                    Country = "AU",
                    Coordinate = new Coordinate {Latitude = -32.583328, Longitude = 139.550003}
                }
            });
            using var cancellation = new CancellationTokenSource();

            await _cityList.PopulateDynamoDbDatabase(cancellation.Token);

            await _mockCityRepository.Received(1).SaveRecord(Arg.Any<DynamoDbCity>(), cancellation.Token);
        }

        [Fact]
        public async Task PopulateDynamoDbDatabase_WhenTheDatasetHasACity_ShouldSaveItWithItsCoordinates()
        {
            _mockCityRepository.GetAllCitiesFromJsonFile().Returns(new List<City>
            {
                new()
                {
                    Id = 2057192,
                    Name = "Yunta",
                    State = "",
                    Country = "AU",
                    Coordinate = new Coordinate {Latitude = -32.583328, Longitude = 139.550003}
                }
            });

            await _cityList.PopulateDynamoDbDatabase();

            await _mockCityRepository.Received(1).SaveRecord(Arg.Is<DynamoDbCity>(city =>
                city.Id == "2057192" && city.Name == "Yunta" &&
                city.Coordinate.Latitude == -32.583328 && city.Coordinate.Longitude == 139.550003));
        }
    }
}
