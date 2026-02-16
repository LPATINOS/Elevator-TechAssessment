using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;

namespace ElevatorSystem.Domain.Interfaces;

/// <summary>
/// Represents an elevator car with its state and operations.
/// This interface defines the contract for elevator behavior in the domain.
/// </summary>
public interface IElevator
{
    /// <summary>Unique identifier for this elevator.</summary>
    int Id { get; }

    /// <summary>Current floor position.</summary>
    int CurrentFloor { get; }

    /// <summary>Current movement direction.</summary>
    Direction CurrentDirection { get; }

    /// <summary>Current operational state.</summary>
    ElevatorState State { get; }

    /// <summary>Floors this elevator needs to visit.</summary>
    IReadOnlyCollection<int> Destinations { get; }

    /// <summary>Number of passengers currently in the elevator.</summary>
    int PassengerCount { get; }

    /// <summary>Adds a floor to the elevator's destination queue.</summary>
    void AddDestination(int floor);

    /// <summary>Moves the elevator one floor in its current direction.</summary>
    Task MoveToNextFloorAsync(CancellationToken cancellationToken = default);

    /// <summary>Processes passenger boarding at the current floor.</summary>
    Task BoardPassengersAsync(IEnumerable<ElevatorCall> calls, CancellationToken cancellationToken = default);

    /// <summary>Removes passengers whose destination is the current floor.</summary>
    /// <returns>Number of passengers who exited.</returns>
    int DeboardPassengers();

    /// <summary>Checks if the elevator should stop at the specified floor.</summary>
    bool ShouldStopAt(int floor);
}
