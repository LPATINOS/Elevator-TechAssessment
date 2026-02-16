using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Domain.Enums;
using ElevatorSystem.Infrastructure.Services;
using ElevatorSystem.Tests.Mocks;
using FluentAssertions;

namespace ElevatorSystem.Tests;

/// <summary>
/// Unit tests for the Elevator entity state management and movement logic.
/// </summary>
public class ElevatorTests
{
    private readonly MockTimeProvider _timeProvider = new();
    private readonly MockElevatorLogger _logger = new();
    private const int FloorTravelTimeMs = 1000;
    private const int BoardingTimeMs = 1000;
    private const int MaxFloors = 10;

    private Elevator CreateElevator(int id = 1) =>
        new(id, _timeProvider, _logger, FloorTravelTimeMs, BoardingTimeMs, MaxFloors);

    [Fact]
    public void NewElevator_StartsOnFloorOneAndIdle()
    {
        var elevator = CreateElevator();

        elevator.CurrentFloor.Should().Be(1);
        elevator.CurrentDirection.Should().Be(Direction.Idle);
        elevator.State.Should().Be(ElevatorState.Idle);
        elevator.PassengerCount.Should().Be(0);
    }

    [Fact]
    public void AddDestination_AboveCurrentFloor_SetsDirectionToUp()
    {
        var elevator = CreateElevator();

        elevator.AddDestination(5);

        elevator.CurrentDirection.Should().Be(Direction.Up);
        elevator.Destinations.Should().Contain(5);
    }

    [Fact]
    public void AddDestination_BelowCurrentFloor_SetsDirectionToDown()
    {
        var elevator = CreateElevator();
        // First move elevator to floor 5
        elevator.AddDestination(5);

        // Simulate moving to floor 5
        for (int i = 0; i < 4; i++)
        {
            elevator.MoveToNextFloorAsync().Wait();
        }
        elevator.DeboardPassengers(); // Clear destination and become idle

        // Now add destination below
        elevator.AddDestination(2);

        elevator.CurrentDirection.Should().Be(Direction.Down);
        elevator.Destinations.Should().Contain(2);
    }

    [Fact]
    public void AddDestination_SameAsCurrentFloor_DoesNothing()
    {
        var elevator = CreateElevator();

        elevator.AddDestination(1); // Already on floor 1

        elevator.Destinations.Should().BeEmpty();
        elevator.CurrentDirection.Should().Be(Direction.Idle);
    }

    [Fact]
    public void AddDestination_OutOfRange_DoesNothing()
    {
        var elevator = CreateElevator();

        elevator.AddDestination(0);
        elevator.AddDestination(11);

        elevator.Destinations.Should().BeEmpty();
    }

    [Fact]
    public async Task MoveToNextFloorAsync_MovesOneFloorInDirection()
    {
        var elevator = CreateElevator();
        elevator.AddDestination(5);

        await elevator.MoveToNextFloorAsync();

        elevator.CurrentFloor.Should().Be(2);
        elevator.State.Should().Be(ElevatorState.Moving);
    }

    [Fact]
    public async Task MoveToNextFloorAsync_WhenIdle_DoesNotMove()
    {
        var elevator = CreateElevator();

        await elevator.MoveToNextFloorAsync();

        elevator.CurrentFloor.Should().Be(1);
    }

    [Fact]
    public void ShouldStopAt_ReturnsTrue_WhenFloorIsDestination()
    {
        var elevator = CreateElevator();
        elevator.AddDestination(5);
        elevator.AddDestination(8);

        elevator.ShouldStopAt(5).Should().BeTrue();
        elevator.ShouldStopAt(8).Should().BeTrue();
        elevator.ShouldStopAt(3).Should().BeFalse();
    }

    [Fact]
    public void DeboardPassengers_RemovesPassengersAtCurrentFloor()
    {
        var elevator = CreateElevator();
        var call = new ElevatorCall
        {
            OriginFloor = 1,
            DestinationFloor = 3
        };
        call.AssignedElevatorId = elevator.Id;

        elevator.BoardPassengersAsync(new[] { call }).Wait();

        elevator.PassengerCount.Should().Be(1);

        // Move to destination floor
        elevator.MoveToNextFloorAsync().Wait(); // Floor 2
        elevator.MoveToNextFloorAsync().Wait(); // Floor 3

        var exited = elevator.DeboardPassengers();

        exited.Should().Be(1);
        elevator.PassengerCount.Should().Be(0);
        call.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task Elevator_ContinuesInDirection_UntilNoMoreDestinations()
    {
        var elevator = CreateElevator();
        var visitedFloors = new List<int>();

        elevator.AddDestination(3);
        elevator.AddDestination(5);

        while (elevator.CurrentDirection != Direction.Idle)
        {
            await elevator.MoveToNextFloorAsync();

            if (elevator.ShouldStopAt(elevator.CurrentFloor))
            {
                visitedFloors.Add(elevator.CurrentFloor);
                elevator.DeboardPassengers();
            }
        }

        // Should visit 3 then 5 (in order, not yo-yo)
        visitedFloors.Should().ContainInConsecutiveOrder(3, 5);
    }

    [Fact]
    public async Task Elevator_ReversesDirection_AfterCompletingAllDestinationsInOneDirection()
    {
        var elevator = CreateElevator();

        // Go up to 5
        elevator.AddDestination(5);
        while (elevator.CurrentFloor < 5)
        {
            await elevator.MoveToNextFloorAsync();
        }
        elevator.DeboardPassengers();

        // Now add destination going down
        elevator.AddDestination(2);

        elevator.CurrentDirection.Should().Be(Direction.Down);

        // Move down
        await elevator.MoveToNextFloorAsync();
        elevator.CurrentFloor.Should().Be(4);
    }
}
