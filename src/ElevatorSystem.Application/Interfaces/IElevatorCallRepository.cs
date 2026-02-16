using ElevatorSystem.Domain.Entities;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Repository interface for persisting and retrieving elevator calls.
/// Implements the Repository pattern for data access abstraction.
/// </summary>
public interface IElevatorCallRepository
{
    /// <summary>
    /// Adds a new elevator call to the repository.
    /// </summary>
    Task AddAsync(ElevatorCall call, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing elevator call.
    /// </summary>
    Task UpdateAsync(ElevatorCall call, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all pending (not completed) calls.
    /// </summary>
    Task<IReadOnlyList<ElevatorCall>> GetPendingCallsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all calls assigned to a specific elevator.
    /// </summary>
    Task<IReadOnlyList<ElevatorCall>> GetCallsByElevatorIdAsync(int elevatorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets call history within a date range for analytics.
    /// </summary>
    Task<IReadOnlyList<ElevatorCall>> GetCallHistoryAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a call as completed.
    /// </summary>
    Task MarkCompletedAsync(Guid callId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes completed calls older than the specified date.
    /// </summary>
    Task PurgeOldCallsAsync(DateTime olderThan, CancellationToken cancellationToken = default);
}
