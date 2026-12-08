using Amazon.DynamoDBv2.DataModel;

namespace weather_repository.Entities
{
    /// <summary>
    /// The <c>coord</c> map stored on a <see cref="DynamoDbCity"/> item. The attribute names are the persisted
    /// ones and must not change, or existing items stop loading.
    /// </summary>
    public class DynamoDbCoordinate
    {
        [DynamoDBProperty("lon")] public double Longitude { get; init; }

        [DynamoDBProperty("lat")] public double Latitude { get; init; }
    }
}
