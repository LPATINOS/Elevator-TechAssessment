using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;

namespace ElevatorSystem.Infrastructure.Services;

/// <summary>
/// Logs elevator system events to the console with timestamps.
/// </summary>
public sealed class ConsoleElevatorLogger : IElevatorLogger
{
    private readonly object _lock = new();

    public void Log(string message)
    {
        lock (_lock)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            Console.WriteLine($"[{timestamp}] {message}");
        }
    }

    public void LogElevatorStatus(int elevatorId, string message)
    {
        Log($"[E{elevatorId}] {message}");
    }

    public void LogCallReceived(ElevatorCall call)
    {
        var direction = call.RequestedDirection == Direction.Up ? "UP" : "DOWN";
        Log($"[CALL] Floor {call.OriginFloor} requesting {direction} to floor {call.DestinationFloor}");
    }

    public void LogCallAssigned(ElevatorCall call, int elevatorId)
    {
        Log($"[DISPATCH] Call from floor {call.OriginFloor} assigned to E{elevatorId}");
    }
}
