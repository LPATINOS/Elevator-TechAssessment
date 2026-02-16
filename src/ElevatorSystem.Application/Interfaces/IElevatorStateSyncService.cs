using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;
using ElevatorSystem.Domain.Interfaces;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Service for synchronizing in-memory elevator state to the database.
///
/// This solves the Singleton/Scoped dependency problem:
/// - Elevator (Singleton) has in-memory state
/// - UnitOfWork (Scoped) handles database access
/// - This service bridges the gap using IServiceScopeFactory
///
/// DESIGN PATTERN: Service Layer
/// - Coordinates between runtime state and persistence
/// </summary>
public interface IElevatorStateSyncService
{
    /// <summary>
    /// Initializes elevator states in the database.
    /// Creates records if they don't exist, or loads existing state.
    /// </summary>
    Task InitializeAsync(int numberOfElevators, CancellationToken ct = default);

    /// <summary>
    /// Syncs a single elevator's state to the database.
    /// Called after elevator moves, changes direction, or passengers board/exit.
    /// </summary>
    Task SyncElevatorStateAsync(IElevator elevator, CancellationToken ct = default);

    /// <summary>
    /// Syncs all elevators' state to the database.
    /// Useful for periodic batch updates.
    /// </summary>
    Task SyncAllElevatorsAsync(IEnumerable<IElevator> elevators, CancellationToken ct = default);

    /// <summary>
    /// Loads persisted state for an elevator.
    /// Used during startup to restore elevator positions.
    /// </summary>
    Task<ElevatorStateEntity?> LoadElevatorStateAsync(int elevatorId, CancellationToken ct = default);

    /// <summary>
    /// Loads all persisted elevator states.
    /// </summary>
    Task<IReadOnlyList<ElevatorStateEntity>> LoadAllElevatorStatesAsync(CancellationToken ct = default);
}
