using ElevatorSystem.Domain.Entities;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Distributed cache service for elevator calls.
/// Used for fast access to active calls across instances.
/// </summary>
public interface ICallCacheService
{
    /// <summary>
    /// Caches a call for quick retrieval.
    /// </summary>
    Task SetCallAsync(ElevatorCall call, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a call from cache.
    /// </summary>
    Task<ElevatorCall?> GetCallAsync(Guid callId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a call from cache.
    /// </summary>
    Task RemoveCallAsync(Guid callId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all pending calls from cache.
    /// </summary>
    Task<IReadOnlyList<ElevatorCall>> GetPendingCallsAsync(CancellationToken cancellationToken = default);
}
