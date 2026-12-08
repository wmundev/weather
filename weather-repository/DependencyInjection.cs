using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using weather_repository.City;
using weather_repository.EmailCode;
using weather_repository.Music;

namespace weather_repository
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<ICityRepository, CityRepository>();
            services.AddSingleton<IEmailCodeRepository, EmailCodeRepository>();
            services.AddSingleton<IMusicRepository, MusicRepository>();
            return services;
        }
    }
}
