using ElevatorSystem.Application.Interfaces;
using ElevatorSystem.Domain.Entities;
using ElevatorSystem.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace ElevatorSystem.Infrastructure.Services;

/// <summary>
/// Generates random elevator calls for the simulation.
/// </summary>
public sealed class CallGeneratorService : ICallGenerator
{
    private readonly int _maxFloor;
    private readonly Random _random = new();

    public CallGeneratorService(IOptions<ElevatorOptions> options)
    {
        _maxFloor = options.Value.NumberOfFloors;
    }

    public ElevatorCall GenerateCall()
    {
        var originFloor = _random.Next(1, _maxFloor + 1);
        int destinationFloor;

        // Ensure destination is different from origin
        do
        {
            destinationFloor = _random.Next(1, _maxFloor + 1);
        } while (destinationFloor == originFloor);

        return new ElevatorCall
        {
            OriginFloor = originFloor,
            DestinationFloor = destinationFloor
        };
    }
}
