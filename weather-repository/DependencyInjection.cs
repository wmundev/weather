using Microsoft.Extensions.DependencyInjection;
using weather_repository.City;

namespace weather_repository
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            services.AddSingleton<ICityRepository, CityRepository>();
            return services;
        }
    }
}
