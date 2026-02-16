using ElevatorSystem.Api.Services;
using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Interfaces;
using ElevatorSystem.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace ElevatorSystem.Api.Extensions;

public static class EndpointExtensions
{
    public static WebApplication MapElevatorEndpoints(this WebApplication app)
    {
        app.MapAuthEndpoints();
        app.MapElevatorSystemEndpoints();
        app.MapCallEndpoints();
        app.MapLogsEndpoints();
        app.MapSimulationEndpoints();
        app.MapHealthEndpoints();

        return app;
    }

    private static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/login", (LoginRequest request, JwtTokenService tokenService) =>
        {
            if (request.Username == "admin" && request.Password == "admin123")
            {
                var token = tokenService.GenerateToken(request.Username, "Admin");
                return Results.Ok(new { token, expiresIn = 3600 });
            }

            if (request.Username == "user" && request.Password == "user123")
            {
                var token = tokenService.GenerateToken(request.Username, "User");
                return Results.Ok(new { token, expiresIn = 3600 });
            }

            return Results.Unauthorized();
        })
        .WithName("Login")
        .WithTags("Authentication")
        .AllowAnonymous();
    }

    private static void MapElevatorSystemEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/elevators")
            .WithTags("Elevators")
            .RequireAuthorization();

        group.MapGet("/", (IElevatorSystemFacade facade) =>
        {
            var status = facade.GetSystemStatus();
            return Results.Ok(status);
        })
        .WithName("GetSystemStatus");

        group.MapGet("/{id:int}", (int id, IElevatorSystemFacade facade) =>
        {
            var status = facade.GetElevatorStatus(id);
            return status is not null ? Results.Ok(status) : Results.NotFound();
        })
        .WithName("GetElevatorStatus");
    }

    private static void MapCallEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/calls")
            .WithTags("Calls")
            .RequireAuthorization();

        group.MapPost("/", async (
            CallRequest request,
            IElevatorSystemFacade facade,
            IUnitOfWork unitOfWork,
            IOptions<ElevatorOptions> options) =>
        {
            var maxFloor = options.Value.NumberOfFloors;

            // Validate floor range
            if (request.FromFloor < 1 || request.FromFloor > maxFloor)
                return Results.BadRequest($"FromFloor must be between 1 and {maxFloor}");

            if (request.ToFloor < 1 || request.ToFloor > maxFloor)
                return Results.BadRequest($"ToFloor must be between 1 and {maxFloor}");

            if (request.FromFloor == request.ToFloor)
                return Results.BadRequest("FromFloor and ToFloor must be different");

            var call = facade.RequestElevator(request.FromFloor, request.ToFloor);

            await unitOfWork.ElevatorCalls.AddAsync(call);
            await unitOfWork.SaveChangesAsync();

            return Results.Created($"/api/calls/{call.Id}", call);
        })
        .WithName("RequestElevator");

        group.MapGet("/pending", (IElevatorSystemFacade facade) =>
        {
            var calls = facade.GetPendingCalls();
            return Results.Ok(calls);
        })
        .WithName("GetPendingCalls");

        group.MapGet("/history", async (DateTime? from, DateTime? to, IUnitOfWork unitOfWork) =>
        {
            var fromDate = from ?? DateTime.UtcNow.AddDays(-1);
            var toDate = to ?? DateTime.UtcNow;

            var calls = await unitOfWork.ElevatorCalls.GetCallHistoryAsync(fromDate, toDate);
            return Results.Ok(calls);
        })
        .WithName("GetCallHistory");
    }

    private static void MapLogsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/logs", (InMemoryElevatorLogger logger, int? count) =>
        {
            var logs = logger.GetRecentLogs(count ?? 50);
            return Results.Ok(logs);
        })
        .WithName("GetLogs")
        .WithTags("Logs")
        .RequireAuthorization();
    }

    private static void MapSimulationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/simulation")
            .WithTags("Simulation")
            .RequireAuthorization();

        group.MapGet("/status", (ElevatorSimulationService simulation) =>
        {
            return Results.Ok(new { randomCallsEnabled = simulation.RandomCallsEnabled });
        })
        .WithName("GetSimulationStatus");

        group.MapPost("/toggle", (ElevatorSimulationService simulation) =>
        {
            var newState = simulation.ToggleRandomCalls();
            return Results.Ok(new { randomCallsEnabled = newState });
        })
        .WithName("ToggleRandomCalls");

        group.MapPost("/start", (ElevatorSimulationService simulation) =>
        {
            simulation.StartRandomCalls();
            return Results.Ok(new { randomCallsEnabled = true });
        })
        .WithName("StartRandomCalls");

        group.MapPost("/stop", (ElevatorSimulationService simulation) =>
        {
            simulation.StopRandomCalls();
            return Results.Ok(new { randomCallsEnabled = false });
        })
        .WithName("StopRandomCalls");
    }

    private static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
            .WithName("HealthCheck")
            .WithTags("Health")
            .AllowAnonymous();
    }
}

// DTOs
public record LoginRequest(string Username, string Password);
public record CallRequest(int FromFloor, int ToFloor);
