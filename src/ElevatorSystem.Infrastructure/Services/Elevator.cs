using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;
using ElevatorSystem.Domain.Interfaces;

namespace ElevatorSystem.Infrastructure.Services;

/// <summary>
/// Elevator implementation with state management and movement logic.
/// Uses a SortedSet for destinations to efficiently serve floors in order.
/// Located in Infrastructure because it depends on ITimeProvider for async operations.
///
/// DESIGN PATTERN: Observer (via OnStateChanged callback)
/// - Elevator notifies observers when state changes
/// - Observers decide what to do (persist to DB, log, etc.)
/// - Keeps Elevator decoupled from persistence concerns
/// </summary>
public sealed class Elevator : IElevator
{
    private readonly ITimeProvider _timeProvider;
    private readonly IElevatorLogger _logger;
    private readonly IElevatorStateSyncService? _syncService;
    private readonly int _floorTravelTimeMs;
    private readonly int _boardingTimeMs;
    private readonly int _maxFloor;

    private readonly SortedSet<int> _upDestinations = [];
    private readonly SortedSet<int> _downDestinations = [];
    private readonly List<ElevatorCall> _passengers = [];

    public int Id { get; }
    public int CurrentFloor { get; private set; } = 1;
    public Direction CurrentDirection { get; private set; } = Direction.Idle;
    public ElevatorState State { get; private set; } = ElevatorState.Idle;
    public int PassengerCount => _passengers.Count;

    public IReadOnlyCollection<int> Destinations =>
        CurrentDirection == Direction.Down
            ? _downDestinations.Concat(_upDestinations).ToList()
            : _upDestinations.Concat(_downDestinations).ToList();

    /// <summary>
    /// Creates a new elevator instance.
    /// </summary>
    /// <param name="id">Elevator identifier</param>
    /// <param name="timeProvider">Time provider for delays</param>
    /// <param name="logger">Logger for events</param>
    /// <param name="floorTravelTimeMs">Milliseconds to travel one floor</param>
    /// <param name="boardingTimeMs">Milliseconds for boarding</param>
    /// <param name="maxFloor">Maximum floor number</param>
    /// <param name="syncService">Optional: Service to sync state to database</param>
    public Elevator(
        int id,
        ITimeProvider timeProvider,
        IElevatorLogger logger,
        int floorTravelTimeMs,
        int boardingTimeMs,
        int maxFloor,
        IElevatorStateSyncService? syncService = null)
    {
        Id = id;
        _timeProvider = timeProvider;
        _logger = logger;
        _floorTravelTimeMs = floorTravelTimeMs;
        _boardingTimeMs = boardingTimeMs;
        _maxFloor = maxFloor;
        _syncService = syncService;
    }

    /// <summary>
    /// Initializes elevator from persisted state (for recovery after restart).
    /// </summary>
    public void RestoreState(ElevatorStateEntity state)
    {
        CurrentFloor = state.CurrentFloor;
        CurrentDirection = state.CurrentDirection;
        State = state.State;
        _logger.LogElevatorStatus(Id, $"State restored: Floor {CurrentFloor}, Direction: {CurrentDirection}");
    }

    public void AddDestination(int floor)
    {
        if (floor < 1 || floor > _maxFloor)
            return;

        if (floor == CurrentFloor)
            return;

        // Add to appropriate set based on direction from current floor
        if (floor > CurrentFloor)
            _upDestinations.Add(floor);
        else
            _downDestinations.Add(floor);

        UpdateDirection();
    }

    public async Task MoveToNextFloorAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentDirection == Direction.Idle)
            return;

        State = ElevatorState.Moving;
        var previousFloor = CurrentFloor;

        await _timeProvider.DelayAsync(_floorTravelTimeMs, cancellationToken);

        CurrentFloor += (int)CurrentDirection;

        _logger.LogElevatorStatus(Id,
            $"Moving {(CurrentDirection == Direction.Up ? "UP" : "DOWN")} from floor {previousFloor} to floor {CurrentFloor}");

        // Sync state to database after moving
        await SyncStateAsync(cancellationToken);
    }

    public async Task BoardPassengersAsync(IEnumerable<ElevatorCall> calls, CancellationToken cancellationToken = default)
    {
        var callsAtFloor = calls.Where(c =>
            c.OriginFloor == CurrentFloor &&
            !c.IsPickedUp &&
            c.AssignedElevatorId == Id).ToList();

        if (callsAtFloor.Count == 0)
            return;

        State = ElevatorState.Boarding;

        foreach (var call in callsAtFloor)
        {
            _passengers.Add(call);
            call.IsPickedUp = true;
            AddDestination(call.DestinationFloor);

            _logger.LogElevatorStatus(Id,
                $"Passenger boarded at floor {CurrentFloor}, destination: floor {call.DestinationFloor}");
        }

        await _timeProvider.DelayAsync(_boardingTimeMs, cancellationToken);

        // Sync state after boarding
        await SyncStateAsync(cancellationToken);
    }

    public int DeboardPassengers()
    {
        var exiting = _passengers.Where(p => p.DestinationFloor == CurrentFloor).ToList();

        foreach (var passenger in exiting)
        {
            _passengers.Remove(passenger);
            passenger.IsCompleted = true;
        }

        // Remove current floor from destinations
        _upDestinations.Remove(CurrentFloor);
        _downDestinations.Remove(CurrentFloor);

        if (exiting.Count > 0)
        {
            State = ElevatorState.Boarding;
            _logger.LogElevatorStatus(Id, $"{exiting.Count} passenger(s) exited at floor {CurrentFloor}");
        }

        UpdateDirection();

        // Sync state in background with proper error handling
        _ = Task.Run(async () =>
        {
            try
            {
                await SyncStateAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogElevatorStatus(Id, $"Background sync failed: {ex.Message}");
            }
        });

        return exiting.Count;
    }

    public bool ShouldStopAt(int floor)
    {
        return _upDestinations.Contains(floor) || _downDestinations.Contains(floor);
    }

    /// <summary>
    /// Syncs current state to database if sync service is available.
    /// </summary>
    private async Task SyncStateAsync(CancellationToken cancellationToken)
    {
        if (_syncService is null) return;

        try
        {
            await _syncService.SyncElevatorStateAsync(this, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected during shutdown - don't log
            throw;
        }
        catch (Exception ex)
        {
            // Log but don't fail - state sync is non-critical for elevator operation
            // Include exception type for better debugging
            _logger.LogElevatorStatus(Id, $"State sync failed ({ex.GetType().Name}): {ex.Message}");
        }
    }

    /// <summary>
    /// Updates the direction based on remaining destinations.
    /// Implements the LOOK algorithm: continue in current direction while there are
    /// destinations, then reverse or become idle.
    /// </summary>
    private void UpdateDirection()
    {
        // If we have destinations in current direction, keep going
        if (CurrentDirection == Direction.Up && _upDestinations.Count > 0)
            return;

        if (CurrentDirection == Direction.Down && _downDestinations.Count > 0)
            return;

        // Check if we need to reverse
        if (CurrentDirection == Direction.Up && _downDestinations.Count > 0)
        {
            CurrentDirection = Direction.Down;
            return;
        }

        if (CurrentDirection == Direction.Down && _upDestinations.Count > 0)
        {
            CurrentDirection = Direction.Up;
            return;
        }

        // If idle, pick a direction if we have destinations
        if (CurrentDirection == Direction.Idle)
        {
            if (_upDestinations.Count > 0)
            {
                CurrentDirection = Direction.Up;
                return;
            }

            if (_downDestinations.Count > 0)
            {
                CurrentDirection = Direction.Down;
                return;
            }
        }

        // No destinations, become idle
        if (_upDestinations.Count == 0 && _downDestinations.Count == 0)
        {
            CurrentDirection = Direction.Idle;
            State = ElevatorState.Idle;
        }
    }
}
