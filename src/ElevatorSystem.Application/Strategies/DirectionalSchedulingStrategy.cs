using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;
using ElevatorSystem.Domain.Interfaces;

namespace ElevatorSystem.Application.Strategies;

/// <summary>
/// Implements a direction-based scheduling algorithm (LOOK variant).
/// Prioritizes elevators already moving toward the call in the same direction,
/// preventing "yo-yo" behavior where elevators reverse direction unnecessarily.
/// </summary>
public sealed class DirectionalSchedulingStrategy : ISchedulingStrategy
{
    public IElevator? SelectElevator(IReadOnlyList<IElevator> elevators, ElevatorCall call)
    {
        // Priority 1: Find an elevator already moving toward this floor in the same direction
        var enRouteElevator = FindEnRouteElevator(elevators, call);
        if (enRouteElevator is not null)
            return enRouteElevator;

        // Priority 2: Find the nearest idle elevator
        var idleElevator = FindNearestIdleElevator(elevators, call.OriginFloor);
        if (idleElevator is not null)
            return idleElevator;

        // Priority 3: Find any elevator that can eventually service this call
        return FindAnyAvailableElevator(elevators, call);
    }

    /// <summary>
    /// Finds an elevator that is moving toward the call floor in the same direction
    /// the passenger wants to travel.
    /// </summary>
    private static IElevator? FindEnRouteElevator(IReadOnlyList<IElevator> elevators, ElevatorCall call)
    {
        return elevators
            .Where(e => e.CurrentDirection == call.RequestedDirection)
            .Where(e => IsMovingToward(e, call.OriginFloor))
            .OrderBy(e => Math.Abs(e.CurrentFloor - call.OriginFloor))
            .FirstOrDefault();
    }

    /// <summary>
    /// Checks if an elevator is moving toward a specific floor.
    /// </summary>
    private static bool IsMovingToward(IElevator elevator, int floor)
    {
        return elevator.CurrentDirection switch
        {
            Direction.Up => floor >= elevator.CurrentFloor,
            Direction.Down => floor <= elevator.CurrentFloor,
            _ => false
        };
    }

    /// <summary>
    /// Finds the idle elevator closest to the specified floor.
    /// </summary>
    private static IElevator? FindNearestIdleElevator(IReadOnlyList<IElevator> elevators, int floor)
    {
        return elevators
            .Where(e => e.CurrentDirection == Direction.Idle)
            .OrderBy(e => Math.Abs(e.CurrentFloor - floor))
            .FirstOrDefault();
    }

    /// <summary>
    /// Finds any available elevator, prioritizing by estimated service time.
    /// </summary>
    private static IElevator? FindAnyAvailableElevator(IReadOnlyList<IElevator> elevators, ElevatorCall call)
    {
        // Select the elevator with fewest destinations (least busy)
        return elevators
            .OrderBy(e => e.Destinations.Count)
            .ThenBy(e => Math.Abs(e.CurrentFloor - call.OriginFloor))
            .FirstOrDefault();
    }
}
