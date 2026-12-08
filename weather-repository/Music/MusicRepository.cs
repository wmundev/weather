using Amazon.DynamoDBv2.DataModel;
using weather_repository.Entities;

namespace weather_repository.Music
{
    public class MusicRepository : IMusicRepository
    {
        // The demo table holds one well-known item; these are its keys.
        private const string MusicArtist = "Dream Theater";
        private const string MusicSongTitle = "Surrounded";

        private readonly IDynamoDBContext _dynamoDbContext;

        public MusicRepository(IDynamoDBContext dynamoDbContext)
        {
            _dynamoDbContext = dynamoDbContext ?? throw new ArgumentNullException(nameof(dynamoDbContext));
        }

        public Task<MusicDto> LoadMusicDto(CancellationToken token = default)
        {
            return _dynamoDbContext.LoadAsync<MusicDto>(MusicArtist, MusicSongTitle, token);
        }
    }
}
