using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using weather_domain.Entities;
using weather_repository.Entities;

namespace weather_backend.Services.Interfaces
{
    public interface ICityList
    {
        /// <summary>
        /// Writes every city in the bundled dataset to DynamoDB. Not exposed over HTTP.
        /// </summary>
        Task PopulateDynamoDbDatabase(CancellationToken cancellationToken = default);

        /// <exception cref="weather_repository.City.CityDatasetUnavailableException">The bundled dataset is missing or cannot be read.</exception>
        IEnumerable<City> GetAllCitiesInAustralia();

        /// <summary>
        /// Returns the stored city with this exact name, or null when there is none. Found cities are cached briefly.
        /// </summary>
        Task<DynamoDbCity?> GetCityInfo(string name, CancellationToken cancellationToken = default);
    }
}
