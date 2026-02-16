using ElevatorSystem.Domain.Entities;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Generates elevator calls for the simulation.
/// Infrastructure layer provides the implementation.
/// </summary>
public interface ICallGenerator
{
    /// <summary>Generates a random elevator call.</summary>
    ElevatorCall GenerateCall();
}
