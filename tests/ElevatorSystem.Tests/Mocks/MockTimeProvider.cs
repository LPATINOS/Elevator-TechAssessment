using ElevatorSystem.Application.Interfaces;

namespace ElevatorSystem.Tests.Mocks;

/// <summary>
/// Mock time provider for testing - executes immediately without delays.
/// </summary>
public sealed class MockTimeProvider : ITimeProvider
{
    private DateTime _currentTime = DateTime.UtcNow;

    public DateTime UtcNow => _currentTime;

    /// <summary>
    /// Advances the mock time by the specified duration.
    /// </summary>
    public void Advance(TimeSpan duration) => _currentTime += duration;

    /// <summary>
    /// Completes immediately for testing purposes.
    /// </summary>
    public Task DelayAsync(int milliseconds, CancellationToken cancellationToken = default)
    {
        _currentTime += TimeSpan.FromMilliseconds(milliseconds);
        return Task.CompletedTask;
    }
}
