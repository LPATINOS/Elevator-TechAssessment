using ElevatorSystem.Domain.Enums;

namespace ElevatorSystem.Domain.Entities;

/// Represents a request from a passenger to use an elevator tracking the lifecycle of a passenger's journey.

public sealed class ElevatorCall
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// Floor where the passenger is waiting.
    public required int OriginFloor { get; init; }

    /// Floor where the passenger wants to go.
    public required int DestinationFloor { get; init; }

    ///Direction the passenger wants to travel
    public Direction RequestedDirection =>
        DestinationFloor > OriginFloor ? Direction.Up : Direction.Down;

    /// <summary>When the call was made.</summary>
    public DateTime RequestedAt { get; init; } = DateTime.UtcNow;

    /// <summary>ID of the elevator assigned to this call, if any.</summary>
    public int? AssignedElevatorId { get; set; }

    /// <summary>Whether the passenger has been picked up.</summary>
    public bool IsPickedUp { get; set; }

    /// <summary>Whether the passenger has been delivered to destination.</summary>
    public bool IsCompleted { get; set; }

    /// <summary>When the passenger was picked up.</summary>
    public DateTime? PickedUpAt { get; set; }

    /// <summary>When the passenger was delivered to destination.</summary>
    public DateTime? CompletedAt { get; set; }
}
