using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Interfaces;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Strategy interface for selecting which elevator should respond to a call.
/// Follows the Strategy Pattern to allow different scheduling algorithms.
/// </summary>
public interface ISchedulingStrategy
{
    /// <summary>
    /// Selects the most appropriate elevator for the given call.
    /// </summary>
    /// <param name="elevators">Available elevators.</param>
    /// <param name="call">The call to be serviced.</param>
    /// <returns>The selected elevator, or null if none available.</returns>
    IElevator? SelectElevator(IReadOnlyList<IElevator> elevators, ElevatorCall call);
}
