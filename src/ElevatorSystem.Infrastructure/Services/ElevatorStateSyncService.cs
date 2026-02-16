using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ElevatorSystem.Infrastructure.Services;

/// <summary>
/// Synchronizes in-memory elevator state to the database.
///
/// KEY CONCEPT: Singleton service accessing Scoped services
///
/// Problem:
/// - Elevator is Singleton (lives for app lifetime, has in-memory state)
/// - UnitOfWork is Scoped (one per HTTP request)
/// - Singleton cannot inject Scoped directly!
///
/// Solution:
/// - Use IServiceScopeFactory to create a new scope
/// - Get UnitOfWork from the scope
/// - Perform database operation
/// - Dispose scope when done
///
/// This pattern is essential when:
/// - Background services need database access
/// - Singleton services need to persist data
/// - You need to access Scoped services outside of an HTTP request
/// </summary>
public sealed class ElevatorStateSyncService : IElevatorStateSyncService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IElevatorLogger _logger;

    public ElevatorStateSyncService(
        IServiceScopeFactory scopeFactory,
        IElevatorLogger logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task InitializeAsync(int numberOfElevators, CancellationToken ct = default)
    {
        // Create a scope to access Scoped services
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        await unitOfWork.ElevatorStates.InitializeAsync(numberOfElevators, ct);

        _logger.Log($"Initialized {numberOfElevators} elevator states in database");
    }

    public async Task SyncElevatorStateAsync(IElevator elevator, CancellationToken ct = default)
    {
        // Create a scope for this operation
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        // Load existing state or create new
        var state = await unitOfWork.ElevatorStates.GetByIdAsync(elevator.Id, ct);

        if (state is null)
        {
            // Create new state
            state = new ElevatorStateEntity
            {
                Id = elevator.Id,
                CurrentFloor = elevator.CurrentFloor,
                CurrentDirection = elevator.CurrentDirection,
                State = elevator.State,
                PassengerCount = elevator.PassengerCount,
                LastUpdatedAt = DateTime.UtcNow
            };
            await unitOfWork.ElevatorStates.AddAsync(state, ct);
        }
        else
        {
            // Update existing state
            state.CurrentFloor = elevator.CurrentFloor;
            state.CurrentDirection = elevator.CurrentDirection;
            state.State = elevator.State;
            state.PassengerCount = elevator.PassengerCount;
            state.LastUpdatedAt = DateTime.UtcNow;
            await unitOfWork.ElevatorStates.UpdateAsync(state, ct);
        }

        // Commit changes
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task SyncAllElevatorsAsync(IEnumerable<IElevator> elevators, CancellationToken ct = default)
    {
        // Create a single scope for batch operation
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        foreach (var elevator in elevators)
        {
            var state = await unitOfWork.ElevatorStates.GetByIdAsync(elevator.Id, ct);

            if (state is null)
            {
                state = new ElevatorStateEntity
                {
                    Id = elevator.Id,
                    CurrentFloor = elevator.CurrentFloor,
                    CurrentDirection = elevator.CurrentDirection,
                    State = elevator.State,
                    PassengerCount = elevator.PassengerCount,
                    LastUpdatedAt = DateTime.UtcNow
                };
                await unitOfWork.ElevatorStates.AddAsync(state, ct);
            }
            else
            {
                state.CurrentFloor = elevator.CurrentFloor;
                state.CurrentDirection = elevator.CurrentDirection;
                state.State = elevator.State;
                state.PassengerCount = elevator.PassengerCount;
                state.LastUpdatedAt = DateTime.UtcNow;
                await unitOfWork.ElevatorStates.UpdateAsync(state, ct);
            }
        }

        // Single commit for all elevators (batch efficiency!)
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<ElevatorStateEntity?> LoadElevatorStateAsync(int elevatorId, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        return await unitOfWork.ElevatorStates.GetByIdAsync(elevatorId, ct);
    }

    public async Task<IReadOnlyList<ElevatorStateEntity>> LoadAllElevatorStatesAsync(CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        return await unitOfWork.ElevatorStates.GetAllAsync(ct);
    }
}
