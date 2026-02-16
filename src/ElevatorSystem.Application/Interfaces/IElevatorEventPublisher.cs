using ElevatorSystem.Domain.Entities;

namespace ElevatorSystem.Application.Interfaces;

/// <summary>
/// Observer Pattern: Publisher interface for elevator system events.
/// Allows subscribers to receive notifications about elevator activities.
/// </summary>
public interface IElevatorEventPublisher
{
    /// <summary>
    /// Subscribes to elevator events.
    /// </summary>
    void Subscribe(IElevatorEventSubscriber subscriber);

    /// <summary>
    /// Unsubscribes from elevator events.
    /// </summary>
    void Unsubscribe(IElevatorEventSubscriber subscriber);

    /// <summary>
    /// Publishes a call received event.
    /// </summary>
    void PublishCallReceived(ElevatorCall call);

    /// <summary>
    /// Publishes a call assigned event.
    /// </summary>
    void PublishCallAssigned(ElevatorCall call, int elevatorId);

    /// <summary>
    /// Publishes a passenger boarded event.
    /// </summary>
    void PublishPassengerBoarded(ElevatorCall call, int elevatorId);

    /// <summary>
    /// Publishes a passenger delivered event.
    /// </summary>
    void PublishPassengerDelivered(ElevatorCall call, int elevatorId);

    /// <summary>
    /// Publishes an elevator moved event.
    /// </summary>
    void PublishElevatorMoved(int elevatorId, int fromFloor, int toFloor);
}

/// <summary>
/// Observer Pattern: Subscriber interface for elevator system events.
/// Implement this to receive notifications about elevator activities.
/// </summary>
public interface IElevatorEventSubscriber
{
    void OnCallReceived(ElevatorCall call);
    void OnCallAssigned(ElevatorCall call, int elevatorId);
    void OnPassengerBoarded(ElevatorCall call, int elevatorId);
    void OnPassengerDelivered(ElevatorCall call, int elevatorId);
    void OnElevatorMoved(int elevatorId, int fromFloor, int toFloor);
}
