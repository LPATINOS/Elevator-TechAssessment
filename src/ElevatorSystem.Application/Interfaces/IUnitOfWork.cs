namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Unit of Work pattern interface.
/// Coordinates multiple repository operations within a single transaction.
/// Ensures all changes are committed atomically or rolled back together.
///
/// DESIGN PATTERN: Unit of Work
/// - Tracks changes across multiple repositories
/// - Commits all changes in a single transaction
/// - Ensures data consistency
/// </summary>
public interface IUnitOfWork : IDisposable
{
    /// <summary>
    /// Repository for elevator call operations (passenger requests).
    /// </summary>
    IElevatorCallRepository ElevatorCalls { get; }

    /// <summary>
    /// Repository for elevator state operations (position, direction).
    /// </summary>
    IElevatorStateRepository ElevatorStates { get; }

    /// <summary>
    /// Saves all pending changes to the database.
    /// </summary>
    /// <returns>Number of affected rows.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins a database transaction for complex operations.
    /// </summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Commits the current transaction.
    /// </summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rolls back the current transaction.
    /// </summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
