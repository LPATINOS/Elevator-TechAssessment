using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElevatorSystem.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of the elevator state repository.
/// Handles persistence operations for elevator state.
///
/// DESIGN PATTERN: Repository
/// - Encapsulates data access logic
/// - Domain doesn't know about EF Core
///
/// NOTE: Does NOT call SaveChanges - UnitOfWork handles commits.
/// </summary>
public sealed class ElevatorStateRepository : IElevatorStateRepository
{
    private readonly ElevatorDbContext _context;

    public ElevatorStateRepository(ElevatorDbContext context)
    {
        _context = context;
    }

    public async Task<ElevatorStateEntity?> GetByIdAsync(int elevatorId, CancellationToken ct = default)
    {
        return await _context.ElevatorStates.FindAsync([elevatorId], ct);
    }

    public async Task<IReadOnlyList<ElevatorStateEntity>> GetAllAsync(CancellationToken ct = default)
    {
        return await _context.ElevatorStates
            .OrderBy(e => e.Id)
            .ToListAsync(ct);
    }

    public async Task AddAsync(ElevatorStateEntity state, CancellationToken ct = default)
    {
        await _context.ElevatorStates.AddAsync(state, ct);
        // Note: SaveChanges is called by UnitOfWork
    }

    public Task UpdateAsync(ElevatorStateEntity state, CancellationToken ct = default)
    {
        state.LastUpdatedAt = DateTime.UtcNow;
        _context.ElevatorStates.Update(state);
        // Note: SaveChanges is called by UnitOfWork
        return Task.CompletedTask;
    }

    public async Task InitializeAsync(int numberOfElevators, CancellationToken ct = default)
    {
        var existingCount = await _context.ElevatorStates.CountAsync(ct);

        if (existingCount >= numberOfElevators)
            return; // Already initialized

        // Create missing elevator states
        for (var i = existingCount + 1; i <= numberOfElevators; i++)
        {
            var exists = await _context.ElevatorStates.AnyAsync(e => e.Id == i, ct);
            if (!exists)
            {
                var state = ElevatorStateEntity.CreateNew(i);
                await _context.ElevatorStates.AddAsync(state, ct);
            }
        }

        // Save immediately for initialization
        await _context.SaveChangesAsync(ct);
    }
}
