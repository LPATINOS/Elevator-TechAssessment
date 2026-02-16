import { useState } from 'react';
import type { FormEvent } from 'react';

interface Props {
  onRequestElevator: (fromFloor: number, toFloor: number) => void;
}

const FLOORS = Array.from({ length: 10 }, (_, i) => i + 1);

export default function CallPanel({ onRequestElevator }: Props) {
  const [fromFloor, setFromFloor] = useState(1);
  const [toFloor, setToFloor] = useState(10);
  const [error, setError] = useState('');

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setError('');

    if (fromFloor === toFloor) {
      setError('Origin and destination must be different');
      return;
    }

    onRequestElevator(fromFloor, toFloor);
    setError('');
  };

  return (
    <div className="call-panel">
      <h3>Request Elevator</h3>

      <form onSubmit={handleSubmit}>
        <div className="form-row">
          <div className="form-group">
            <label htmlFor="fromFloor">From Floor</label>
            <select
              id="fromFloor"
              value={fromFloor}
              onChange={(e) => setFromFloor(Number(e.target.value))}
            >
              {FLOORS.map((floor) => (
                <option key={floor} value={floor}>
                  {floor}
                </option>
              ))}
            </select>
          </div>

          <div className="form-group">
            <label htmlFor="toFloor">To Floor</label>
            <select
              id="toFloor"
              value={toFloor}
              onChange={(e) => setToFloor(Number(e.target.value))}
            >
              {FLOORS.map((floor) => (
                <option key={floor} value={floor}>
                  {floor}
                </option>
              ))}
            </select>
          </div>
        </div>

        {error && <div className="error-message">{error}</div>}

        <button type="submit" className="call-btn">
          Call Elevator
        </button>
      </form>

      <div className="quick-calls">
        <p>Quick Actions:</p>
        <div className="quick-buttons">
          <button onClick={() => onRequestElevator(1, 10)}>
            1 → 10
          </button>
          <button onClick={() => onRequestElevator(10, 1)}>
            10 → 1
          </button>
          <button onClick={() => onRequestElevator(5, 1)}>
            5 → 1
          </button>
          <button onClick={() => onRequestElevator(3, 8)}>
            3 → 8
          </button>
        </div>
      </div>
    </div>
  );
}
