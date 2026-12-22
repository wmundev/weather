namespace weather_repository.City
{
    /// <summary>
    /// The bundled city dataset is missing, unreadable or not valid JSON. The file is gitignored, so this is what
    /// a deployment or clone that never ran <c>scripts/download-city-list.sh</c> looks like.
    /// </summary>
    public sealed class CityDatasetUnavailableException(string path, Exception innerException)
        : Exception($"The city dataset at '{path}' could not be loaded.", innerException);
}
