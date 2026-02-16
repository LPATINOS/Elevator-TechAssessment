using System.Text;
using ElevatorSystem.Api.Configuration;
using ElevatorSystem.Api.Services;
using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Application.Services;
using ElevatorSystem.Application.Strategies;
using ElevatorSystem.Domain.Interfaces;
using ElevatorSystem.Infrastructure.Caching;
using ElevatorSystem.Infrastructure.Configuration;
using ElevatorSystem.Infrastructure.Persistence;
using ElevatorSystem.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace ElevatorSystem.Api.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddElevatorConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<ElevatorOptions>(configuration.GetSection(ElevatorOptions.SectionName));
        return services;
    }

    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()!;

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.Secret))
                };
            });

        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("ElevatorDb");
        var isProduction = environment.IsProduction();

        if (isProduction && !string.IsNullOrEmpty(connectionString))
        {
            services.AddDbContext<ElevatorDbContext>(options =>
                options.UseNpgsql(connectionString));
        }
        else
        {
            connectionString ??= "Data Source=elevator.db";
            services.AddDbContext<ElevatorDbContext>(options =>
                options.UseSqlite(connectionString));
        }

        return services;
    }

    public static IServiceCollection AddCaching(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var redisConnection = configuration.GetSection("Redis")?["ConnectionString"];

        if (environment.IsProduction() && !string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "ElevatorSystem:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        return services;
    }

    public static IServiceCollection AddElevatorServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Scoped Services (per HTTP request)
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Singleton Services (application-wide state)
        services.AddSingleton<ITimeProvider, SystemTimeProvider>();
        services.AddSingleton<ICallGenerator, CallGeneratorService>();
        services.AddSingleton<InMemoryElevatorLogger>();
        services.AddSingleton<IElevatorLogger>(sp => sp.GetRequiredService<InMemoryElevatorLogger>());
        services.AddSingleton<ISchedulingStrategy, DirectionalSchedulingStrategy>();
        services.AddSingleton<ICallCacheService, RedisCallCacheService>();
        services.AddSingleton<JwtTokenService>();
        services.AddSingleton<IElevatorStateSyncService, ElevatorStateSyncService>();

        // SchedulingService - Singleton (manages in-memory call state)
        services.AddSingleton<SchedulingService>(sp =>
            new SchedulingService(
                sp.GetRequiredService<ISchedulingStrategy>(),
                sp.GetRequiredService<IElevatorLogger>()));

        // ElevatorSystemFacade - Singleton with elevators
        services.AddSingleton<IElevatorSystemFacade>(sp =>
        {
            var facade = new ElevatorSystemFacade(
                sp.GetRequiredService<SchedulingService>(),
                sp.GetRequiredService<ICallGenerator>());

            var options = configuration
                .GetSection(ElevatorOptions.SectionName)
                .Get<ElevatorOptions>() ?? new ElevatorOptions();

            var timeProvider = sp.GetRequiredService<ITimeProvider>();
            var logger = sp.GetRequiredService<IElevatorLogger>();
            var syncService = sp.GetRequiredService<IElevatorStateSyncService>();

            var elevators = Enumerable.Range(1, options.NumberOfElevators)
                .Select(id => new Elevator(
                    id,
                    timeProvider,
                    logger,
                    options.FloorTravelTimeMs,
                    options.BoardingTimeMs,
                    options.NumberOfFloors,
                    syncService))
                .Cast<IElevator>()
                .ToList();

            facade.RegisterElevators(elevators);
            return facade;
        });

        // Background Simulation Service
        services.AddSingleton<ElevatorSimulationService>();
        services.AddHostedService(sp => sp.GetRequiredService<ElevatorSimulationService>());

        return services;
    }

    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Elevator Control System API",
                Version = "v1",
                Description = "REST API for controlling the elevator system"
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header. Enter 'Bearer' [space] and then your token.",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer"
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }

    public static IServiceCollection AddCorsPolicies(this IServiceCollection services)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("ReactApp", policy =>
            {
                policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        return services;
    }
}
