using weather_repository.Entities;

namespace weather_repository.City
{
    public interface ICityRepository
    {
        IEnumerable<weather_domain.Entities.City> GetAllCitiesFromJsonFile();
        Task<DynamoDbCity?> GetCity(string name, CancellationToken cancellationToken = default);
        Task SaveRecord(DynamoDbCity obj, CancellationToken cancellationToken = default);
    }
}
