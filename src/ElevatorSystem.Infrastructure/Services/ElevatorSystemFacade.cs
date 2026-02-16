using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Application.Services;
using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;
using ElevatorSystem.Domain.Interfaces;

namespace ElevatorSystem.Infrastructure.Services;

/// <summary>
/// Facade Pattern: Provides a simplified interface to the elevator system.
/// Coordinates between SchedulingService, Elevators, and Repository.
/// </summary>
public sealed class ElevatorSystemFacade : IElevatorSystemFacade
{
    private readonly SchedulingService _schedulingService;
    private readonly IElevatorCallRepository? _repository;
    private readonly ICallGenerator _callGenerator;
    private readonly List<IElevator> _elevators;

    public ElevatorSystemFacade(
        SchedulingService schedulingService,
        ICallGenerator callGenerator,
        IElevatorCallRepository? repository = null)
    {
        _schedulingService = schedulingService;
        _callGenerator = callGenerator;
        _repository = repository;
        _elevators = new List<IElevator>();
    }

    /// <inheritdoc />
    public void RegisterElevators(IReadOnlyList<IElevator> elevators)
    {
        _elevators.Clear();
        _elevators.AddRange(elevators);
    }

    /// <inheritdoc />
    public IReadOnlyList<IElevator> GetAllElevators()
    {
        return _elevators.AsReadOnly();
    }

    /// <inheritdoc />
    public ElevatorCall RequestElevator(int fromFloor, int toFloor)
    {
        var call = new ElevatorCall
        {
            OriginFloor = fromFloor,
            DestinationFloor = toFloor
        };

        _schedulingService.AddCall(call, _elevators);
        return call;
    }

    /// <inheritdoc />
    public ElevatorSystemStatus GetSystemStatus()
    {
        var elevatorStatuses = _elevators.Select(e => new ElevatorStatus
        {
            Id = e.Id,
            CurrentFloor = e.CurrentFloor,
            Direction = e.CurrentDirection.ToString(),
            State = e.State.ToString(),
            PassengerCount = e.PassengerCount,
            Destinations = e.Destinations
        }).ToList();

        return new ElevatorSystemStatus
        {
            TotalElevators = _elevators.Count,
            IdleElevators = _elevators.Count(e => e.CurrentDirection == Direction.Idle),
            ActiveElevators = _elevators.Count(e => e.CurrentDirection != Direction.Idle),
            PendingCalls = GetPendingCalls().Count,
            Elevators = elevatorStatuses
        };
    }

    /// <inheritdoc />
    public ElevatorStatus? GetElevatorStatus(int elevatorId)
    {
        var elevator = _elevators.FirstOrDefault(e => e.Id == elevatorId);
        if (elevator is null)
            return null;

        return new ElevatorStatus
        {
            Id = elevator.Id,
            CurrentFloor = elevator.CurrentFloor,
            Direction = elevator.CurrentDirection.ToString(),
            State = elevator.State.ToString(),
            PassengerCount = elevator.PassengerCount,
            Destinations = elevator.Destinations
        };
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ElevatorCall>> GetCallHistoryAsync(DateTime from, DateTime to)
    {
        if (_repository is null)
            return [];

        return await _repository.GetCallHistoryAsync(from, to);
    }

    /// <inheritdoc />
    public IReadOnlyList<ElevatorCall> GetPendingCalls()
    {
        return _schedulingService.GetPendingCalls();
    }
}
