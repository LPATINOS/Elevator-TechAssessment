using System.Collections.Concurrent;
using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;

namespace ElevatorSystem.Api.Services;

/// <summary>
/// In-memory logger that stores logs for retrieval via API.
/// Thread-safe circular buffer to prevent unbounded growth.
/// </summary>
public sealed class InMemoryElevatorLogger : IElevatorLogger
{
    private readonly ConcurrentQueue<LogEntry> _logs = new();
    private const int MaxLogEntries = 100;

    public record LogEntry(DateTime Timestamp, string Message, string Level);

    public void Log(string message)
    {
        AddLog(message, "INFO");
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    public void LogCallReceived(ElevatorCall call)
    {
        var direction = call.DestinationFloor > call.OriginFloor ? "UP" : "DOWN";
        var message = $"[CALL] {direction} request received: Floor {call.OriginFloor} → Floor {call.DestinationFloor}";
        AddLog(message, "CALL");
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    public void LogCallAssigned(ElevatorCall call, int elevatorId)
    {
        var message = $"[ASSIGNED] Call from floor {call.OriginFloor} assigned to Elevator {elevatorId}";
        AddLog(message, "ASSIGNED");
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    public void LogElevatorStatus(int elevatorId, string status)
    {
        var message = $"[E{elevatorId}] {status}";
        AddLog(message, "ELEVATOR");
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    /// <summary>
    /// Gets recent logs for API retrieval.
    /// </summary>
    public IReadOnlyList<LogEntry> GetRecentLogs(int count = 50)
    {
        return _logs.TakeLast(count).Reverse().ToList();
    }

    /// <summary>
    /// Gets logs after a specific timestamp for polling.
    /// </summary>
    public IReadOnlyList<LogEntry> GetLogsSince(DateTime since)
    {
        return _logs.Where(l => l.Timestamp > since).ToList();
    }

    private void AddLog(string message, string level)
    {
        _logs.Enqueue(new LogEntry(DateTime.UtcNow, message, level));

        // Keep only last MaxLogEntries
        while (_logs.Count > MaxLogEntries)
        {
            _logs.TryDequeue(out _);
        }
    }
}
