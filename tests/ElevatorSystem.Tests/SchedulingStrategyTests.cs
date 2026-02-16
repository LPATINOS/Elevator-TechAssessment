using ElevatorSystem.Application.Strategies;
using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Interfaces;
using ElevatorSystem.Infrastructure.Services;
using ElevatorSystem.Tests.Mocks;
using FluentAssertions;

namespace ElevatorSystem.Tests;

/// <summary>
/// Unit tests for the DirectionalSchedulingStrategy.
/// Verifies elevator selection logic and prevention of yo-yo behavior.
/// </summary>
public class SchedulingStrategyTests
{
    private readonly MockTimeProvider _timeProvider = new();
    private readonly MockElevatorLogger _logger = new();
    private readonly DirectionalSchedulingStrategy _strategy = new();

    private Elevator CreateElevator(int id, int startingFloor = 1)
    {
        var elevator = new Elevator(id, _timeProvider, _logger, 1000, 1000, 10);

        // Move to starting floor if needed
        if (startingFloor > 1)
        {
            elevator.AddDestination(startingFloor);
            while (elevator.CurrentFloor < startingFloor)
            {
                elevator.MoveToNextFloorAsync().Wait();
            }
            elevator.DeboardPassengers();
        }

        return elevator;
    }

    [Fact]
    public void SelectElevator_SingleIdleElevator_ReturnsIt()
    {
        var elevator = CreateElevator(1);
        var elevators = new List<IElevator> { elevator };

        var call = new ElevatorCall { OriginFloor = 5, DestinationFloor = 8 };

        var selected = _strategy.SelectElevator(elevators, call);

        selected.Should().Be(elevator);
    }

    [Fact]
    public void SelectElevator_MultipleIdleElevators_ReturnsNearest()
    {
        var elevator1 = CreateElevator(1, startingFloor: 1);
        var elevator2 = CreateElevator(2, startingFloor: 8);
        var elevators = new List<IElevator> { elevator1, elevator2 };

        var call = new ElevatorCall { OriginFloor = 7, DestinationFloor = 10 };

        var selected = _strategy.SelectElevator(elevators, call);

        selected.Should().Be(elevator2); // Floor 8 is closer to 7 than floor 1
    }

    [Fact]
    public void SelectElevator_ElevatorMovingTowardCallInSameDirection_SelectsIt()
    {
        var elevator1 = CreateElevator(1, startingFloor: 1);
        var elevator2 = CreateElevator(2, startingFloor: 3);

        // Set elevator2 moving up toward floor 10
        elevator2.AddDestination(10);

        var elevators = new List<IElevator> { elevator1, elevator2 };

        // Call at floor 5, wanting to go UP
        var call = new ElevatorCall { OriginFloor = 5, DestinationFloor = 8 };

        var selected = _strategy.SelectElevator(elevators, call);

        // Elevator2 is already going up and will pass floor 5
        selected.Should().Be(elevator2);
    }

    [Fact]
    public void SelectElevator_ElevatorGoingOppositeDirection_PrefersIdleElevator()
    {
        var idleElevator = CreateElevator(1, startingFloor: 10);
        var movingElevator = CreateElevator(2, startingFloor: 5);

        // Moving elevator is going UP
        movingElevator.AddDestination(8);

        var elevators = new List<IElevator> { idleElevator, movingElevator };

        // Call wants to go DOWN from floor 4
        var call = new ElevatorCall { OriginFloor = 4, DestinationFloor = 1 };

        var selected = _strategy.SelectElevator(elevators, call);

        // Idle elevator should be selected over elevator going opposite direction
        selected.Should().Be(idleElevator);
    }

    [Fact]
    public void SelectElevator_ElevatorMovingAway_DoesNotSelectIt()
    {
        var elevator1 = CreateElevator(1, startingFloor: 8);
        var elevator2 = CreateElevator(2, startingFloor: 1);

        // Elevator1 moving UP (away from floor 5)
        elevator1.AddDestination(10);

        var elevators = new List<IElevator> { elevator1, elevator2 };

        // Call at floor 5 wanting to go UP
        var call = new ElevatorCall { OriginFloor = 5, DestinationFloor = 7 };

        var selected = _strategy.SelectElevator(elevators, call);

        // Should select idle elevator2, not elevator1 that's moving away
        selected.Should().Be(elevator2);
    }

    [Fact]
    public void SelectElevator_AllElevatorsBusy_SelectsLeastBusy()
    {
        // Both elevators going DOWN (opposite to call direction)
        var elevator1 = CreateElevator(1, startingFloor: 8);
        var elevator2 = CreateElevator(2, startingFloor: 8);

        // Elevator1 has more destinations (going down)
        elevator1.AddDestination(5);
        elevator1.AddDestination(3);
        elevator1.AddDestination(1);

        // Elevator2 has fewer destinations (going down)
        elevator2.AddDestination(6);

        var elevators = new List<IElevator> { elevator1, elevator2 };

        // Call wants to go UP - neither elevator is en route in same direction
        var call = new ElevatorCall { OriginFloor = 3, DestinationFloor = 10 };

        var selected = _strategy.SelectElevator(elevators, call);

        // Should prefer elevator2 (fewer destinations) since no idle and none en route
        selected.Should().Be(elevator2);
    }

    [Fact]
    public void SelectElevator_NoElevators_ReturnsNull()
    {
        var elevators = new List<IElevator>();
        var call = new ElevatorCall { OriginFloor = 5, DestinationFloor = 8 };

        var selected = _strategy.SelectElevator(elevators, call);

        selected.Should().BeNull();
    }
}
