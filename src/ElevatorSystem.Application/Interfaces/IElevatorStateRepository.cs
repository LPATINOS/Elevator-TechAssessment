using ElevatorSystem.Domain.Entities;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Repository interface for persisting and retrieving elevator state.
/// Implements the Repository pattern for elevator state data access.
///
/// SOLID: Interface Segregation - Focused only on elevator state operations.
/// SOLID: Dependency Inversion - Application depends on abstraction, not EF Core.
/// </summary>
public interface IElevatorStateRepository
{
    /// <summary>
    /// Gets the state of a specific elevator.
    /// </summary>
    Task<ElevatorStateEntity?> GetByIdAsync(int elevatorId, CancellationToken ct = default);

    /// <summary>
    /// Gets the state of all elevators.
    /// </summary>
    Task<IReadOnlyList<ElevatorStateEntity>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Adds a new elevator state (used during initialization).
    /// </summary>
    Task AddAsync(ElevatorStateEntity state, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing elevator state.
    /// Called when elevator moves, changes direction, or passengers board/exit.
    /// </summary>
    Task UpdateAsync(ElevatorStateEntity state, CancellationToken ct = default);

    /// <summary>
    /// Initializes elevator states if they don't exist.
    /// Creates default state for each elevator.
    /// </summary>
    Task InitializeAsync(int numberOfElevators, CancellationToken ct = default);
}
