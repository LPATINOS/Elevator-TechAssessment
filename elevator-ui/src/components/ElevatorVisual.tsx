import type { ElevatorStatus } from '../types/index.ts';

interface Props {
  elevator: ElevatorStatus;
}

const TOTAL_FLOORS = 10;

export default function ElevatorVisual({ elevator }: Props) {
  const getDirectionIcon = () => {
    switch (elevator.direction) {
      case 'Up':
        return '▲';
      case 'Down':
        return '▼';
      default:
        return '●';
    }
  };

  const getStateClass = () => {
    switch (elevator.state) {
      case 'Moving':
        return 'moving';
      case 'Boarding':
        return 'boarding';
      default:
        return 'idle';
    }
  };

  return (
    <div className={`elevator-card ${getStateClass()}`}>
      <div className="elevator-header">
        <h3>Elevator {elevator.id}</h3>
        <span className={`direction ${elevator.direction.toLowerCase()}`}>
          {getDirectionIcon()}
        </span>
      </div>

      <div className="elevator-shaft">
        {Array.from({ length: TOTAL_FLOORS }, (_, i) => TOTAL_FLOORS - i).map(
          (floor) => (
            <div
              key={floor}
              className={`floor-row ${
                elevator.currentFloor === floor ? 'current' : ''
              } ${elevator.destinations.includes(floor) ? 'destination' : ''}`}
            >
              <span className="floor-number">{floor}</span>
              <div className="floor-indicator">
                {elevator.currentFloor === floor && (
                  <div className={`elevator-car ${getStateClass()}`}>
                    <span className="car-icon">{getDirectionIcon()}</span>
                    {elevator.passengerCount > 0 && (
                      <span className="passenger-count">
                        {elevator.passengerCount}
                      </span>
                    )}
                  </div>
                )}
                {elevator.destinations.includes(floor) &&
                  elevator.currentFloor !== floor && (
                    <span className="stop-marker">◆</span>
                  )}
              </div>
            </div>
          )
        )}
      </div>

      <div className="elevator-info">
        <span className="state-badge">{elevator.state}</span>
        <span className="floor-badge">Floor {elevator.currentFloor}</span>
        {elevator.destinations.length > 0 && (
          <span className="destinations">
            Stops: {elevator.destinations.join(', ')}
          </span>
        )}
      </div>
    </div>
  );
}
