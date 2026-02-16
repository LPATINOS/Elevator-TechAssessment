using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Application.Services;
using ElevatorSystem.Domain.Enums;
using ElevatorSystem.Domain.Interfaces;
using Microsoft.Extensions.Hosting;

namespace ElevatorSystem.Api.Services;

/// <summary>
/// Background service that runs the elevator simulation.
/// Generates random calls and moves elevators to pick up/drop off passengers.
/// Random call generation can be toggled on/off via API.
/// </summary>
public sealed class ElevatorSimulationService : BackgroundService
{
    private readonly IElevatorSystemFacade _facade;
    private readonly SchedulingService _schedulingService;
    private readonly ICallGenerator _callGenerator;
    private readonly IElevatorLogger _logger;
    private readonly Random _random = new();

    // Configuration
    private const int MinCallIntervalMs = 3000;  // 3 seconds
    private const int MaxCallIntervalMs = 8000;  // 8 seconds

    // State - random call generation is OFF by default (user controls it)
    private bool _randomCallsEnabled = false;

    /// <summary>
    /// Whether random call generation is enabled.
    /// </summary>
    public bool RandomCallsEnabled => _randomCallsEnabled;

    public ElevatorSimulationService(
        IElevatorSystemFacade facade,
        SchedulingService schedulingService,
        ICallGenerator callGenerator,
        IElevatorLogger logger)
    {
        _facade = facade;
        _schedulingService = schedulingService;
        _callGenerator = callGenerator;
        _logger = logger;
    }

    /// <summary>
    /// Enables random call generation.
    /// </summary>
    public void StartRandomCalls()
    {
        _randomCallsEnabled = true;
        _logger.Log("[SIMULATION] Random call generation STARTED");
    }

    /// <summary>
    /// Disables random call generation.
    /// </summary>
    public void StopRandomCalls()
    {
        _randomCallsEnabled = false;
        _logger.Log("[SIMULATION] Random call generation STOPPED");
    }

    /// <summary>
    /// Toggles random call generation.
    /// </summary>
    public bool ToggleRandomCalls()
    {
        _randomCallsEnabled = !_randomCallsEnabled;
        _logger.Log($"[SIMULATION] Random call generation {(_randomCallsEnabled ? "STARTED" : "STOPPED")}");
        return _randomCallsEnabled;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.Log("[SIMULATION] Elevator simulation started");
        _logger.Log("[SIMULATION] Random calls are OFF - use the toggle button to enable");

        // Start concurrent tasks
        var elevatorTasks = _facade.GetAllElevators()
            .Select(e => RunElevatorLoopAsync(e, stoppingToken));
        var callGeneratorTask = RunCallGeneratorAsync(stoppingToken);
        var statusTask = RunStatusUpdatesAsync(stoppingToken);

        try
        {
            await Task.WhenAll(elevatorTasks.Append(callGeneratorTask).Append(statusTask));
        }
        catch (OperationCanceledException)
        {
            _logger.Log("[SIMULATION] Elevator simulation stopped");
        }
    }

    /// <summary>
    /// Main loop for a single elevator - moves and processes passengers.
    /// Implements LOOK algorithm: keep going in one direction until no more stops.
    /// </summary>
    private async Task RunElevatorLoopAsync(IElevator elevator, CancellationToken cancellationToken)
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
                        var exited = elevator.DeboardPassengers();
                        if (exited > 0)
                        {
                            _logger.Log($"[E{elevator.Id}] {exited} passenger(s) exited at floor {elevator.CurrentFloor}");
                        }

                        // Board waiting passengers
                        // IMPORTANT: ToList() materializes the collection to avoid deferred execution issues
                        // Without this, the IEnumerable would be re-evaluated after BoardPassengersAsync
                        // sets IsPickedUp=true, causing the foreach to find no calls
                        var calls = _schedulingService.GetCallsForElevatorAtFloor(
                            elevator.Id, elevator.CurrentFloor).ToList();

                        if (calls.Any())
                        {
                            await elevator.BoardPassengersAsync(calls, cancellationToken);
                            foreach (var call in calls)
                            {
                                _schedulingService.MarkCallAsActive(call);
                                _logger.Log($"[E{elevator.Id}] Passenger boarded at floor {call.OriginFloor} → floor {call.DestinationFloor}");
                            }
                        }
                    }

                    _schedulingService.RemoveCompletedCalls();
                }
                else
                {
                    // Idle - check if there are passengers waiting at current floor
                    // IMPORTANT: ToList() to avoid deferred execution issues
                    var calls = _schedulingService.GetCallsForElevatorAtFloor(
                        elevator.Id, elevator.CurrentFloor).ToList();

                    if (calls.Any())
                    {
                        await elevator.BoardPassengersAsync(calls, cancellationToken);
                        foreach (var call in calls)
                        {
                            _schedulingService.MarkCallAsActive(call);
                            _logger.Log($"[E{elevator.Id}] Passenger boarded at floor {call.OriginFloor} → floor {call.DestinationFloor}");
                        }
                    }

                    // Wait briefly before checking again
                    await Task.Delay(200, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Generates random calls at intervals to simulate building traffic.
    /// Only generates calls when _randomCallsEnabled is true.
    /// </summary>
    private async Task RunCallGeneratorAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                // Only generate calls if enabled
                if (_randomCallsEnabled)
                {
                    var call = _callGenerator.GenerateCall();
                    var elevators = _facade.GetAllElevators().ToList();
                    _schedulingService.AddCall(call, elevators);

                    var direction = call.DestinationFloor > call.OriginFloor ? "UP" : "DOWN";
                    _logger.Log($"[RANDOM] {direction} request: Floor {call.OriginFloor} → Floor {call.DestinationFloor} (assigned to E{call.AssignedElevatorId})");

                    // Random delay until next call
                    var delay = _random.Next(MinCallIntervalMs, MaxCallIntervalMs + 1);
                    await Task.Delay(delay, cancellationToken);
                }
                else
                {
                    // Check again in 500ms if random calls are enabled
                    await Task.Delay(500, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Periodically outputs status and processes pending calls.
    /// </summary>
    private async Task RunStatusUpdatesAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(5000, cancellationToken);

                // Try to assign any unassigned calls
                var elevators = _facade.GetAllElevators().ToList();
                _schedulingService.ProcessPendingCalls(elevators);

                // Log status
                var status = string.Join(" | ", elevators.Select(e =>
                {
                    var dir = e.CurrentDirection switch
                    {
                        Direction.Up => "↑",
                        Direction.Down => "↓",
                        _ => "●"
                    };
                    return $"E{e.Id}:F{e.CurrentFloor}{dir}({e.PassengerCount}p)";
                }));

                _logger.Log($"[STATUS] {status}");
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
