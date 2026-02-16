using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Interfaces;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Facade Pattern: Provides a simplified interface to the elevator system subsystems.
/// Hides the complexity of SchedulingService, Elevators, and Repository interactions.
/// </summary>
public interface IElevatorSystemFacade
{
    /// <summary>
    /// Requests an elevator from one floor to another.
    /// Handles call creation, scheduling, and persistence internally.
    /// </summary>
    /// <param name="fromFloor">Origin floor</param>
    /// <param name="toFloor">Destination floor</param>
    /// <returns>The created elevator call with assigned elevator info</returns>
    ElevatorCall RequestElevator(int fromFloor, int toFloor);

    /// <summary>
    /// Gets the current status of all elevators in the system.
    /// </summary>
    ElevatorSystemStatus GetSystemStatus();

    /// <summary>
    /// Gets the status of a specific elevator.
    /// </summary>
    ElevatorStatus? GetElevatorStatus(int elevatorId);

    /// <summary>
    /// Gets call history for analytics.
    /// </summary>
    Task<IReadOnlyList<ElevatorCall>> GetCallHistoryAsync(DateTime from, DateTime to);

    /// <summary>
    /// Gets pending calls waiting to be serviced.
    /// </summary>
    IReadOnlyList<ElevatorCall> GetPendingCalls();

    /// <summary>
    /// Gets all elevator instances for simulation.
    /// </summary>
    IReadOnlyList<IElevator> GetAllElevators();

    /// <summary>
    /// Registers elevators with the facade (called during startup).
    /// </summary>
    void RegisterElevators(IReadOnlyList<IElevator> elevators);
}

/// <summary>
/// Represents the overall system status.
/// </summary>
public record ElevatorSystemStatus
{
    public required int TotalElevators { get; init; }
    public required int IdleElevators { get; init; }
    public required int ActiveElevators { get; init; }
    public required int PendingCalls { get; init; }
    public required IReadOnlyList<ElevatorStatus> Elevators { get; init; }
}

/// <summary>
/// Represents individual elevator status.
/// </summary>
public record ElevatorStatus
{
    public required int Id { get; init; }
    public required int CurrentFloor { get; init; }
    public required string Direction { get; init; }
    public required string State { get; init; }
    public required int PassengerCount { get; init; }
    public required IReadOnlyCollection<int> Destinations { get; init; }
}
