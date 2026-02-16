using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Application.Services;
using ElevatorSystem.Domain.Enums;
using ElevatorSystem.Domain.Interfaces;
using ElevatorSystem.Infrastructure.Configuration;
using ElevatorSystem.Infrastructure.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ElevatorSystem.Services;

/// <summary>
/// Main orchestrator that coordinates elevators, call generation, and scheduling.
/// Runs as a background service managing the simulation lifecycle.
///
/// Responsibilities:
/// - Initialize elevators (with optional state restoration)
/// - Run elevator movement loops
/// - Generate random calls
/// - Periodic status updates
/// </summary>
public sealed class ElevatorControllerService : BackgroundService
{
    private readonly List<Elevator> _elevators;
    private readonly SchedulingService _schedulingService;
    private readonly ICallGenerator _callGenerator;
    private readonly IElevatorLogger _logger;
    private readonly IElevatorStateSyncService? _syncService;
    private readonly ElevatorOptions _options;
    private readonly ITimeProvider _timeProvider;
    private readonly Random _random = new();

    public ElevatorControllerService(
        ITimeProvider timeProvider,
        IElevatorLogger logger,
        SchedulingService schedulingService,
        ICallGenerator callGenerator,
        IOptions<ElevatorOptions> options,
        IElevatorStateSyncService? syncService = null)
    {
        _schedulingService = schedulingService;
        _callGenerator = callGenerator;
        _logger = logger;
        _options = options.Value;
        _syncService = syncService;
        _timeProvider = timeProvider;

        // Initialize elevators (will restore state in ExecuteAsync if sync service available)
        _elevators = Enumerable.Range(1, _options.NumberOfElevators)
            .Select(id => new Elevator(
                id,
                timeProvider,
                logger,
                _options.FloorTravelTimeMs,
                _options.BoardingTimeMs,
                _options.NumberOfFloors,
                syncService))  // Pass sync service to elevator
            .ToList();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.Log($"[SYSTEM] Elevator simulation started - {_options.NumberOfElevators} elevators, {_options.NumberOfFloors} floors");

        // Initialize and restore elevator states from database
        await InitializeElevatorStatesAsync(stoppingToken);

        _logger.Log("[SYSTEM] Press Ctrl+C to stop");
        _logger.Log(new string('-', 60));

        // Start concurrent tasks
        var elevatorTasks = _elevators.Select(e => RunElevatorLoopAsync(e, stoppingToken));
        var callGeneratorTask = RunCallGeneratorAsync(stoppingToken);
        var statusTask = RunStatusUpdatesAsync(stoppingToken);

        try
        {
            await Task.WhenAll(elevatorTasks.Append(callGeneratorTask).Append(statusTask));
        }
        catch (OperationCanceledException)
        {
            _logger.Log("[SYSTEM] Elevator simulation stopped");
        }
    }

    /// <summary>
    /// Initializes elevator states in database and restores positions if available.
    /// </summary>
    private async Task InitializeElevatorStatesAsync(CancellationToken cancellationToken)
    {
        if (_syncService is null)
        {
            _logger.Log("[SYSTEM] State persistence disabled - elevators start at floor 1");
            return;
        }

        try
        {
            // Initialize states in database (creates if not exist)
            await _syncService.InitializeAsync(_options.NumberOfElevators, cancellationToken);

            // Load and restore existing states
            var states = await _syncService.LoadAllElevatorStatesAsync(cancellationToken);

            foreach (var state in states)
            {
                var elevator = _elevators.FirstOrDefault(e => e.Id == state.Id);
                if (elevator is not null)
                {
                    elevator.RestoreState(state);
                }
            }

            _logger.Log($"[SYSTEM] Restored {states.Count} elevator states from database");
        }
        catch (OperationCanceledException)
        {
            // Shutdown requested - don't log as error
            throw;
        }
        catch (Exception ex)
        {
            // Log full exception details for debugging
            _logger.Log($"[SYSTEM] WARNING: Failed to restore elevator states");
            _logger.Log($"[SYSTEM] Error: {ex.GetType().Name}: {ex.Message}");
            if (ex.InnerException is not null)
            {
                _logger.Log($"[SYSTEM] Inner: {ex.InnerException.Message}");
            }
            _logger.Log("[SYSTEM] Elevators starting at default floor 1 - state will be synced on first movement");
        }
    }

    /// <summary>
    /// Main loop for a single elevator - moves and processes passengers.
    /// </summary>
    private async Task RunElevatorLoopAsync(Elevator elevator, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (elevator.CurrentDirection != Direction.Idle)
                {
                    // Move to next floor
                    await elevator.MoveToNextFloorAsync(cancellationToken);

                    // Check if we should stop at this floor
                    if (elevator.ShouldStopAt(elevator.CurrentFloor))
                    {
                        // Deboard passengers first
                        elevator.DeboardPassengers();

                        // Board waiting passengers
                        var calls = _schedulingService.GetCallsForElevatorAtFloor(
                            elevator.Id, elevator.CurrentFloor);

                        await elevator.BoardPassengersAsync(calls, cancellationToken);

                        foreach (var call in calls)
                        {
                            _schedulingService.MarkCallAsActive(call);
                        }
                    }

                    _schedulingService.RemoveCompletedCalls();
                }
                else
                {
                    // Idle - wait briefly before checking again
                    await Task.Delay(100, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Generates random calls at configured intervals.
    /// </summary>
    private async Task RunCallGeneratorAsync(CancellationToken cancellationToken)
    {
        // Initial delay before first call
        await Task.Delay(1000, cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var call = _callGenerator.GenerateCall();
                _schedulingService.AddCall(call, _elevators.Cast<IElevator>().ToList());

                // Random delay until next call
                var delay = _random.Next(_options.MinCallIntervalMs, _options.MaxCallIntervalMs + 1);
                await Task.Delay(delay, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Periodically outputs status summary.
    /// </summary>
    private async Task RunStatusUpdatesAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(5000, cancellationToken);
                RenderStatus();

                // Try to assign any unassigned calls
                _schedulingService.ProcessPendingCalls(_elevators.Cast<IElevator>().ToList());
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void RenderStatus()
    {
        var status = string.Join(" | ", _elevators.Select(e =>
        {
            var dir = e.CurrentDirection switch
            {
                Direction.Up => "^",
                Direction.Down => "v",
                _ => "*"
            };
            return $"E{e.Id}:F{e.CurrentFloor}{dir}({e.PassengerCount})";
        }));

        _logger.Log($"[STATUS] {status}");
    }
}
