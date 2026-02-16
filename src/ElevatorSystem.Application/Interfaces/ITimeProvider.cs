namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Abstraction for time-based operations to enable testability.
/// Infrastructure layer provides the implementation.
/// </summary>
public interface ITimeProvider
{
    /// <summary>Gets the current UTC time.</summary>
    DateTime UtcNow { get; }

    /// <summary>Delays execution for the specified duration.</summary>
    Task DelayAsync(int milliseconds, CancellationToken cancellationToken = default);
}
