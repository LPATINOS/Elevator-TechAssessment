using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElevatorSystem.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of the elevator call repository.
/// Handles persistence operations for elevator calls.
/// </summary>
public sealed class ElevatorCallRepository : IElevatorCallRepository
{
    private readonly ElevatorDbContext _context;

    public ElevatorCallRepository(ElevatorDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(ElevatorCall call, CancellationToken cancellationToken = default)
    {
        await _context.ElevatorCalls.AddAsync(call, cancellationToken);
        // Note: SaveChanges is called by UnitOfWork, not the repository
    }

    public Task UpdateAsync(ElevatorCall call, CancellationToken cancellationToken = default)
    {
        _context.ElevatorCalls.Update(call);
        // Note: SaveChanges is called by UnitOfWork, not the repository
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ElevatorCall>> GetPendingCallsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.ElevatorCalls
            .Where(c => !c.IsCompleted)
            .OrderBy(c => c.RequestedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ElevatorCall>> GetCallsByElevatorIdAsync(int elevatorId, CancellationToken cancellationToken = default)
    {
        return await _context.ElevatorCalls
            .Where(c => c.AssignedElevatorId == elevatorId && !c.IsCompleted)
            .OrderBy(c => c.RequestedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ElevatorCall>> GetCallHistoryAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        return await _context.ElevatorCalls
            .Where(c => c.RequestedAt >= from && c.RequestedAt <= to)
            .OrderByDescending(c => c.RequestedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkCompletedAsync(Guid callId, CancellationToken cancellationToken = default)
    {
        var call = await _context.ElevatorCalls.FindAsync([callId], cancellationToken);
        if (call != null)
        {
            call.IsCompleted = true;
            call.CompletedAt = DateTime.UtcNow;
            // Note: SaveChanges is called by UnitOfWork, not the repository
        }
    }

    public async Task PurgeOldCallsAsync(DateTime olderThan, CancellationToken cancellationToken = default)
    {
        await _context.ElevatorCalls
            .Where(c => c.IsCompleted && c.CompletedAt < olderThan)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
