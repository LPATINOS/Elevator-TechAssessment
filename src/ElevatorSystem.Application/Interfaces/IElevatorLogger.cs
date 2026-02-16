using ElevatorSystem.Domain.Entities;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Abstraction for logging elevator system events.
/// Infrastructure layer provides the implementation.
/// </summary>
public interface IElevatorLogger
{
    /// <summary>Logs a general system message.</summary>
    void Log(string message);

    /// <summary>Logs an elevator-specific status message.</summary>
    void LogElevatorStatus(int elevatorId, string message);

    /// <summary>Logs a new call received.</summary>
    void LogCallReceived(ElevatorCall call);

    /// <summary>Logs call assignment to an elevator.</summary>
    void LogCallAssigned(ElevatorCall call, int elevatorId);
}
