using weather_repository.Entities;

namespace weather_repository.Music
{
    public interface IMusicRepository
    {
        Task<MusicDto> LoadMusicDto(CancellationToken token = default);
    }
}
