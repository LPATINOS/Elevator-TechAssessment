namespace ElevatorSystem.Domain.Enums;

/// <summary>
/// Represents the current operational state of an elevator.
/// </summary>
public enum ElevatorState
{
    /// <summary>Elevator is stationary with no pending destinations.</summary>
    Idle,

    /// <summary>Elevator is moving between floors.</summary>
    Moving,

    /// <summary>Elevator is stopped and passengers are boarding/deboarding.</summary>
    Boarding
}
