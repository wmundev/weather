using System;
using weather_domain.Entities;
using weather_repository.Entities;

namespace weather_backend.Contracts.Responses
{
    /// <summary>
    /// A city as returned by <c>GET /city/{name}</c>. Serialises to the same shape the DynamoDB row did
    /// (<c>id</c>, <c>name</c>, <c>state</c>, <c>country</c>, <c>coordinate</c> with <c>lon</c>/<c>lat</c>).
    /// </summary>
    public sealed record CityResponse
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
        public required string State { get; init; }
        public required string Country { get; init; }
        public required Coordinate Coordinate { get; init; }

        public static CityResponse From(DynamoDbCity city)
        {
            ArgumentNullException.ThrowIfNull(city);

            return new CityResponse
            {
                Id = city.Id,
                Name = city.Name,
                State = city.State,
                Country = city.Country,
                Coordinate = new Coordinate { Longitude = city.Coordinate.Longitude, Latitude = city.Coordinate.Latitude }
            };
        }
    }
}
