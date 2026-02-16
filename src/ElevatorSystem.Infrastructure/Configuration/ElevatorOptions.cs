namespace ElevatorSystem.Infrastructure.Configuration;

/// <summary>
/// Configuration options for the elevator system.
/// Loaded from appsettings.json via the Options pattern.
/// </summary>
public sealed class ElevatorOptions
{
    public const string SectionName = "ElevatorSystem";

    /// <summary>Total number of floors in the building.</summary>
    public int NumberOfFloors { get; set; } = 10;

    /// <summary>Total number of elevators.</summary>
    public int NumberOfElevators { get; set; } = 4;

    /// <summary>Time in milliseconds for an elevator to travel one floor (10 seconds per spec).</summary>
    public int FloorTravelTimeMs { get; set; } = 10000;

    /// <summary>Time in milliseconds for passengers to board/deboard (10 seconds per spec).</summary>
    public int BoardingTimeMs { get; set; } = 10000;

    /// <summary>Minimum interval between random call generation.</summary>
    public int MinCallIntervalMs { get; set; } = 2000;

    /// <summary>Maximum interval between random call generation.</summary>
    public int MaxCallIntervalMs { get; set; } = 5000;
}
