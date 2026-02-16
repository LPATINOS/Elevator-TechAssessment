using ElevatorSystem.Application.Interfaces;

namespace ElevatorSystem.Infrastructure.Services;

/// <summary>
/// Production implementation using real system time.
/// </summary>
public sealed class SystemTimeProvider : ITimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;

    public async Task DelayAsync(int milliseconds, CancellationToken cancellationToken = default)
    {
        await Task.Delay(milliseconds, cancellationToken);
    }
}
