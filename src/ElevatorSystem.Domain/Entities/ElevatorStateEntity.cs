using ElevatorSystem.Domain.Enums;

namespace ElevatorSystem.Domain.Entities;

/// <summary>
/// Persisted state of an elevator.
/// Allows system recovery after application restart.
///
/// This is a DOMAIN ENTITY because:
/// - Has unique identity (Id)
/// - Is persisted to database
/// - Has NO external dependencies (pure data)
///
/// Note: Named ElevatorStateEntity to avoid conflict with ElevatorState enum.
/// </summary>
public sealed class ElevatorStateEntity
{
    /// <summary>
    /// Elevator identifier (1, 2, 3, 4, etc.)
    /// This is the primary key.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Current floor position of the elevator.
    /// </summary>
    public int CurrentFloor { get; set; } = 1;

    /// <summary>
    /// Current movement direction.
    /// </summary>
    public Direction CurrentDirection { get; set; } = Direction.Idle;

    /// <summary>
    /// Current operational state.
    /// </summary>
    public ElevatorState State { get; set; } = ElevatorState.Idle;

    /// <summary>
    /// Number of passengers currently in the elevator.
    /// </summary>
    public int PassengerCount { get; set; }

    /// <summary>
    /// When this state was last updated.
    /// Useful for diagnostics and stale state detection.
    /// </summary>
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Creates a new elevator state with default values.
    /// </summary>
    public static ElevatorStateEntity CreateNew(int elevatorId) => new()
    {
        Id = elevatorId,
        CurrentFloor = 1,
        CurrentDirection = Direction.Idle,
        State = ElevatorState.Idle,
        PassengerCount = 0,
        LastUpdatedAt = DateTime.UtcNow
    };
}
