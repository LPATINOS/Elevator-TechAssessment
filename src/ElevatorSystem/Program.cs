using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Application.Services;
using ElevatorSystem.Application.Strategies;
using ElevatorSystem.Infrastructure.Caching;
using ElevatorSystem.Infrastructure.Configuration;
using ElevatorSystem.Infrastructure.Persistence;
using ElevatorSystem.Infrastructure.Services;
using ElevatorSystem.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ElevatorSystem;

/// <summary>
/// Entry point for the Elevator Control System simulation.
/// This is the Composition Root in Clean Architecture - where all dependencies are wired up.
/// Supports both Development (SQLite) and Production (PostgreSQL + Redis) configurations.
/// </summary>
public static class Program
{
    public static async Task Main(string[] args)
    {
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureAppConfiguration((context, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
                config.AddJsonFile($"appsettings.{context.HostingEnvironment.EnvironmentName}.json", optional: true);
                config.AddEnvironmentVariables();
            })
            .ConfigureServices((context, services) =>
            {
                var isProduction = context.HostingEnvironment.IsProduction();

                // Configuration (Infrastructure)
                services.Configure<ElevatorOptions>(
                    context.Configuration.GetSection(ElevatorOptions.SectionName));

                // Database Configuration - Environment-based
                ConfigureDatabase(services, context.Configuration, isProduction);

                // Caching Configuration - Redis in Production
                ConfigureCaching(services, context.Configuration, isProduction);

                // ============================================
                // Scoped Services (for database access)
                // ============================================
                services.AddScoped<IUnitOfWork, UnitOfWork>();
                services.AddScoped<IElevatorCallRepository, ElevatorCallRepository>();
                services.AddScoped<IElevatorStateRepository, ElevatorStateRepository>();

                // ============================================
                // Singleton Services
                // ============================================
                // Infrastructure implementations
                services.AddSingleton<ITimeProvider, SystemTimeProvider>();
                services.AddSingleton<ICallGenerator, CallGeneratorService>();
                services.AddSingleton<IElevatorLogger, ConsoleElevatorLogger>();

                // State Sync Service - Singleton that uses IServiceScopeFactory
                // to access Scoped services (UnitOfWork) safely
                services.AddSingleton<IElevatorStateSyncService, ElevatorStateSyncService>();

                // Application Layer - Strategies and Services
                services.AddSingleton<ISchedulingStrategy, DirectionalSchedulingStrategy>();
                services.AddSingleton<SchedulingService>(sp =>
                    new SchedulingService(
                        sp.GetRequiredService<ISchedulingStrategy>(),
                        sp.GetRequiredService<IElevatorLogger>()));

                // Hosted Service (orchestrates the simulation)
                services.AddHostedService<ElevatorControllerService>();
            })
            .ConfigureLogging(logging =>
            {
                // Suppress default logging to keep console output clean
                logging.ClearProviders();
            })
            .Build();

        // Ensure database is created
        using (var scope = host.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetService<ElevatorDbContext>();
            dbContext?.Database.EnsureCreated();
        }

        await host.RunAsync();
    }

    /// <summary>
    /// Configures database based on environment.
    /// Development: SQLite (file-based, no setup required)
    /// Production: PostgreSQL (containerized, full RDBMS)
    /// </summary>
    private static void ConfigureDatabase(
        IServiceCollection services,
        IConfiguration configuration,
        bool isProduction)
    {
        var connectionString = configuration.GetConnectionString("ElevatorDb");

        if (isProduction && !string.IsNullOrEmpty(connectionString))
        {
            // Production: PostgreSQL (Scoped for proper request isolation)
            services.AddDbContext<ElevatorDbContext>(options =>
                options.UseNpgsql(connectionString));
        }
        else
        {
            // Development: SQLite (Scoped for proper request isolation)
            connectionString ??= "Data Source=elevator.db";
            services.AddDbContext<ElevatorDbContext>(options =>
                options.UseSqlite(connectionString));
        }
    }

    /// <summary>
    /// Configures caching based on environment.
    /// Development: In-memory cache (no external dependencies)
    /// Production: Redis (distributed, containerized)
    /// </summary>
    private static void ConfigureCaching(
        IServiceCollection services,
        IConfiguration configuration,
        bool isProduction)
    {
        var redisConnection = configuration.GetSection("Redis")?["ConnectionString"];

        if (isProduction && !string.IsNullOrEmpty(redisConnection))
        {
            // Production: Redis distributed cache
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "ElevatorSystem:";
            });
            services.AddSingleton<ICallCacheService, RedisCallCacheService>();
        }
        else
        {
            // Development: In-memory distributed cache
            services.AddDistributedMemoryCache();
            services.AddSingleton<ICallCacheService, RedisCallCacheService>();
        }
    }
}
