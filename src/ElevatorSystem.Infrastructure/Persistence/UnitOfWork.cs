using ElevatorSystem.Application.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace ElevatorSystem.Infrastructure.Persistence;

/// <summary>
/// Unit of Work implementation using Entity Framework Core.
/// Manages transactions and coordinates repository operations.
/// </summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ElevatorDbContext _context;
    private readonly IElevatorCallRepository _elevatorCallRepository;
    private readonly IElevatorStateRepository _elevatorStateRepository;
    private IDbContextTransaction? _currentTransaction;
    private bool _disposed;

    public UnitOfWork(ElevatorDbContext context)
    {
        _context = context;
        _elevatorCallRepository = new ElevatorCallRepository(context);
        _elevatorStateRepository = new ElevatorStateRepository(context);
    }

    public IElevatorCallRepository ElevatorCalls => _elevatorCallRepository;
    public IElevatorStateRepository ElevatorStates => _elevatorStateRepository;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction != null)
        {
            throw new InvalidOperationException("A transaction is already in progress.");
        }

        _currentTransaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction == null)
        {
            throw new InvalidOperationException("No transaction in progress.");
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await _currentTransaction.CommitAsync(cancellationToken);
        }
        finally
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction == null)
        {
            throw new InvalidOperationException("No transaction in progress.");
        }

        try
        {
            await _currentTransaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        _currentTransaction?.Dispose();
        _context.Dispose();
        _disposed = true;
    }
}
