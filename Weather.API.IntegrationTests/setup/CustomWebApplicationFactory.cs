using System;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using weather_backend.Services.Scheduler;

namespace Weather.API.IntegrationTests.setup
{
    #region snippet1

    public class CustomWebApplicationFactory<TStartup> : WebApplicationFactory<TStartup> where TStartup : class
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                // var descriptor = services.SingleOrDefault(
                //     d => d.ServiceType ==
                //          typeof(DbContextOptions<ApplicationDbContext>));
                //
                // services.Remove(descriptor);

                // services.AddDbContext<ApplicationDbContext>(options =>
                // {
                // options.UseInMemoryDatabase("InMemoryDbForTesting");
                // });

                services.AddSingleton<IHostLifetime, NoopHostLifetime>();

                var sp = services.BuildServiceProvider();

                using (var scope = sp.CreateScope())
                {
                    var scopedServices = scope.ServiceProvider;
                    // var db = scopedServices.GetRequiredService<ApplicationDbContext>();
                    var logger = scopedServices
                        .GetRequiredService<ILogger<CustomWebApplicationFactory<TStartup>>>();

                    // db.Database.EnsureCreated();

                    try
                    {
                        // Utilities.InitializeDbForTests(db);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "An error occurred seeding the " +
                                            "database with test messages. Error: {Message}", ex.Message);
                    }
                }
            });

            // The daily digest would call OpenWeatherMap and Parameter Store and send a real email if a test run
            // crossed 22:00 UTC. No test drives it through the host; SchedulerTest in weather-test covers it.
            builder.ConfigureTestServices(services =>
            {
                var scheduler = services.SingleOrDefault(descriptor =>
                    descriptor.ServiceType == typeof(IHostedService) && descriptor.ImplementationType == typeof(Scheduler));
                if (scheduler is not null)
                {
                    services.Remove(scheduler);
                }
            });
        }
    }

    #endregion
}
