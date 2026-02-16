import { useState, useEffect, useCallback } from 'react';
import { useAuth } from '../context/AuthContext';
import { elevatorApi, callApi, logsApi, simulationApi } from '../services/api';
import type { LogEntry } from '../services/api';
import type { ElevatorSystemStatus, ElevatorCall } from '../types';
import ElevatorVisual from './ElevatorVisual';
import CallPanel from '../components/CallPanel.tsx';
import LogsPanel from '../components/LogsPanel.tsx';

const POLL_INTERVAL = 2000; // 2 seconds

export default function Dashboard() {
  const { logout } = useAuth();
  const [systemStatus, setSystemStatus] = useState<ElevatorSystemStatus | null>(null);
  const [pendingCalls, setPendingCalls] = useState<ElevatorCall[]>([]);
  const [logs, setLogs] = useState<LogEntry[]>([]);
  const [randomCallsEnabled, setRandomCallsEnabled] = useState(false);
  const [error, setError] = useState('');
  const [isLoading, setIsLoading] = useState(true);

  const fetchData = useCallback(async () => {
    try {
      const [status, calls, newLogs, simStatus] = await Promise.all([
        elevatorApi.getSystemStatus(),
        callApi.getPendingCalls(),
        logsApi.getLogs(50),
        simulationApi.getStatus(),
      ]);
      setSystemStatus(status);
      setPendingCalls(calls);
      setLogs(newLogs);
      setRandomCallsEnabled(simStatus.randomCallsEnabled);
      setError('');
    } catch {
      setError('Failed to fetch elevator status');
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchData();
    const interval = setInterval(fetchData, POLL_INTERVAL);
    return () => clearInterval(interval);
  }, [fetchData]);

  const handleCallRequest = async (fromFloor: number, toFloor: number) => {
    try {
      await callApi.requestElevator({ fromFloor, toFloor });
      fetchData();
    } catch {
      setError('Failed to request elevator');
    }
  };

  const handleToggleRandomCalls = async () => {
    try {
      const result = await simulationApi.toggle();
      setRandomCallsEnabled(result.randomCallsEnabled);
    } catch {
      setError('Failed to toggle random calls');
    }
  };

  if (isLoading) {
    return (
      <div className="dashboard loading">
        <div className="spinner"></div>
        <p>Loading elevator status...</p>
      </div>
    );
  }

  return (
    <div className="dashboard">
      <header className="dashboard-header">
        <h1>Elevator Control System</h1>
        <div className="header-actions">
          <div className="status-summary">
            <span className="stat">
              <strong>{systemStatus?.activeElevators || 0}</strong> Active
            </span>
            <span className="stat">
              <strong>{systemStatus?.idleElevators || 0}</strong> Idle
            </span>
            <span className="stat">
              <strong>{pendingCalls.length}</strong> Pending Calls
            </span>
          </div>
          <button onClick={logout} className="logout-btn">
            Logout
          </button>
        </div>
      </header>

      {error && <div className="error-banner">{error}</div>}

      <main className="dashboard-content">
        <section className="elevators-section">
          <h2>Elevator Status</h2>
          <div className="elevator-grid">
            {systemStatus?.elevators.map((elevator) => (
              <ElevatorVisual key={elevator.id} elevator={elevator} />
            ))}
          </div>

          <LogsPanel logs={logs} />
        </section>

        <aside className="control-panel">
          <CallPanel onRequestElevator={handleCallRequest} />

          <div className="simulation-control">
            <h3>Random Call Generator</h3>
            <p className="simulation-status">
              Status: <strong className={randomCallsEnabled ? 'active' : 'inactive'}>
                {randomCallsEnabled ? 'Running' : 'Stopped'}
              </strong>
            </p>
            <button
              onClick={handleToggleRandomCalls}
              className={`simulation-btn ${randomCallsEnabled ? 'stop' : 'start'}`}
            >
              {randomCallsEnabled ? 'Stop Random Calls' : 'Start Random Calls'}
            </button>
            <p className="simulation-info">
              {randomCallsEnabled
                ? 'Generating random calls every 3-8 seconds'
                : 'Click to simulate building traffic'}
            </p>
          </div>

          <div className="pending-calls">
            <h3>Pending Calls ({pendingCalls.length})</h3>
            {pendingCalls.length === 0 ? (
              <p className="no-calls">No pending calls</p>
            ) : (
              <ul>
                {pendingCalls.map((call) => (
                  <li key={call.id}>
                    Floor {call.originFloor} → Floor {call.destinationFloor}
                    {call.assignedElevatorId && (
                      <span className="assigned">
                        (E{call.assignedElevatorId})
                      </span>
                    )}
                  </li>
                ))}
              </ul>
            )}
          </div>
        </aside>
      </main>
    </div>
  );
}
