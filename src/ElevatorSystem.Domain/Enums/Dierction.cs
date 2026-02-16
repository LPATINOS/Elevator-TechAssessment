namespace ElevatorSystem.Domain.Enums;

/// <summary>
/// Represents elevator movement direction.
/// The int values (-1, 0, 1) allow arithmetic operations for floor calculations.
/// </summary>
public enum Direction
{
    Down = -1,   
    Idle = 0,    // Not moving
    Up = 1       // Moving up (add to current floor)
}