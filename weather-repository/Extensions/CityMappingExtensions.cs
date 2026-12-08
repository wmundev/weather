using System.Globalization;
using weather_repository.Entities;

namespace weather_repository.Extensions
{
    public static class CityMappingExtensions
    {
        // Fully qualified: inside weather_repository, "City" resolves to the weather_repository.City namespace.
        public static DynamoDbCity ToDynamoDbCity(this weather_domain.Entities.City city)
        {
            return new DynamoDbCity
            {
                // Invariant culture: this value becomes a persisted DynamoDB attribute and must not vary by locale.
                Id = city.Id.ToString(CultureInfo.InvariantCulture),
                Name = city.Name,
                State = city.State,
                Country = city.Country,
                Coordinate = new DynamoDbCoordinate { Longitude = city.Coordinate.Longitude, Latitude = city.Coordinate.Latitude }
            };
        }
    }
}
