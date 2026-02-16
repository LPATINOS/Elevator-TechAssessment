using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;

namespace ElevatorSystem.Tests.Mocks;

/// <summary>
/// Mock logger for testing - captures log messages without console output.
/// </summary>
public sealed class MockElevatorLogger : IElevatorLogger
{
    public List<string> Messages { get; } = [];

    public void Log(string message) => Messages.Add(message);

    public void LogElevatorStatus(int elevatorId, string message) =>
        Messages.Add($"[E{elevatorId}] {message}");

    public void LogCallReceived(ElevatorCall call) =>
        Messages.Add($"[CALL] Floor {call.OriginFloor}");

    public void LogCallAssigned(ElevatorCall call, int elevatorId) =>
        Messages.Add($"[DISPATCH] Assigned to E{elevatorId}");
}
