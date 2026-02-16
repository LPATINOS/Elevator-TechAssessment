using System.Collections.Concurrent;
using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;
using ElevatorSystem.Domain.Interfaces;

namespace ElevatorSystem.Application.Services;

/// <summary>
/// Application service managing elevator call queue and assignment.
/// This is a use case orchestrator in Clean Architecture terms.
/// Supports optional persistence via IElevatorCallRepository.
/// </summary>
public sealed class SchedulingService
{
    private readonly ISchedulingStrategy _strategy;
    private readonly IElevatorLogger _logger;
    private readonly IElevatorCallRepository? _repository;
    private readonly ConcurrentDictionary<Guid, ElevatorCall> _pendingCalls = new();
    private readonly ConcurrentDictionary<Guid, ElevatorCall> _activeCalls = new();

    public SchedulingService(ISchedulingStrategy strategy, IElevatorLogger logger)
        : this(strategy, logger, null)
    {
    }

    public SchedulingService(
        ISchedulingStrategy strategy,
        IElevatorLogger logger,
        IElevatorCallRepository? repository)
    {
        _strategy = strategy;
        _logger = logger;
        _repository = repository;
    }

    /// <summary>
    /// Adds a new call and attempts to assign it to an elevator.
    /// </summary>
    public void AddCall(ElevatorCall call, IReadOnlyList<IElevator> elevators)
    {
        _logger.LogCallReceived(call);
        _pendingCalls.TryAdd(call.Id, call);
        AssignCallToElevator(call, elevators);

        // Persist to database if repository is available (fire in background with error handling)
        PersistCallAsync(call, isNew: true);
    }

    /// <summary>
    /// Persists call to database with proper error handling.
    /// Uses Task.Run to avoid blocking the caller while still handling errors.
    /// </summary>
    private void PersistCallAsync(ElevatorCall call, bool isNew)
    {
        if (_repository is null) return;

        _ = Task.Run(async () =>
        {
            try
            {
                if (isNew)
                    await _repository.AddAsync(call);
                else
                    await _repository.UpdateAsync(call);
            }
            catch (Exception ex)
            {
                _logger.Log($"[PERSISTENCE] Failed to persist call {call.Id}: {ex.Message}");
            }
        });
    }

    /// <summary>
    /// Gets all calls assigned to a specific elevator at a specific floor.
    /// </summary>
    public IEnumerable<ElevatorCall> GetCallsForElevatorAtFloor(int elevatorId, int floor)
    {
        return _pendingCalls.Values
            .Concat(_activeCalls.Values)
            .Where(c => c.AssignedElevatorId == elevatorId &&
                        c.OriginFloor == floor &&
                        !c.IsPickedUp);
    }

    /// <summary>
    /// Moves a call from pending to active when passenger boards.
    /// </summary>
    public void MarkCallAsActive(ElevatorCall call)
    {
        _pendingCalls.TryRemove(call.Id, out _);
        _activeCalls.TryAdd(call.Id, call);
        call.PickedUpAt = DateTime.UtcNow;

        // Update persistence with proper error handling
        PersistCallAsync(call, isNew: false);
    }

    /// <summary>
    /// Removes completed calls.
    /// </summary>
    public void RemoveCompletedCalls()
    {
        var completed = _activeCalls.Values.Where(c => c.IsCompleted).ToList();
        foreach (var call in completed)
        {
            _activeCalls.TryRemove(call.Id, out _);
            call.CompletedAt = DateTime.UtcNow;

            // Update persistence with proper error handling
            PersistCallAsync(call, isNew: false);
        }
    }

    /// <summary>
    /// Gets all pending calls (not yet picked up).
    /// </summary>
    public IReadOnlyList<ElevatorCall> GetPendingCalls()
    {
        return _pendingCalls.Values.ToList();
    }

    /// <summary>
    /// Gets all active calls (picked up, in transit).
    /// </summary>
    public IReadOnlyList<ElevatorCall> GetActiveCalls()
    {
        return _activeCalls.Values.ToList();
    }

    /// <summary>
    /// Reassigns any unassigned pending calls.
    /// </summary>
    public void ProcessPendingCalls(IReadOnlyList<IElevator> elevators)
    {
        var unassigned = _pendingCalls.Values
            .Where(c => c.AssignedElevatorId is null)
            .ToList();

        foreach (var call in unassigned)
        {
            AssignCallToElevator(call, elevators);
        }
    }

    private void AssignCallToElevator(ElevatorCall call, IReadOnlyList<IElevator> elevators)
    {
        var elevator = _strategy.SelectElevator(elevators, call);

        if (elevator is not null)
        {
            call.AssignedElevatorId = elevator.Id;
            elevator.AddDestination(call.OriginFloor);
            _logger.LogCallAssigned(call, elevator.Id);

            // Update persistence with proper error handling
            PersistCallAsync(call, isNew: false);
        }
    }
}
