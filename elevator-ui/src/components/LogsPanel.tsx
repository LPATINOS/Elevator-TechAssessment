import { useEffect, useRef, useState } from 'react';
import type { LogEntry } from '../services/api';

interface Props {
  logs: LogEntry[];
}

export default function LogsPanel({ logs }: Props) {
  const containerRef = useRef<HTMLDivElement>(null);
  const [autoScroll, setAutoScroll] = useState(true);

  // Check if user has scrolled up (disable auto-scroll if so)
  const handleScroll = () => {
    const container = containerRef.current;
    if (!container) return;

    const isAtBottom = container.scrollHeight - container.scrollTop - container.clientHeight < 50;
    setAutoScroll(isAtBottom);
  };

  // Auto-scroll only if user hasn't scrolled up
  useEffect(() => {
    if (autoScroll && containerRef.current) {
      containerRef.current.scrollTop = containerRef.current.scrollHeight;
    }
  }, [logs, autoScroll]);

  const getLevelClass = (level: string) => {
    switch (level) {
      case 'CALL':
        return 'log-call';
      case 'ASSIGNED':
        return 'log-assigned';
      case 'ELEVATOR':
        return 'log-elevator';
      case 'STATUS':
        return 'log-status';
      default:
        return 'log-info';
    }
  };

  const formatTime = (timestamp: string) => {
    const date = new Date(timestamp);
    return date.toLocaleTimeString('en-US', { hour12: false });
  };

  return (
    <div className="logs-panel">
      <h3>Simulation Logs</h3>
      <div className="logs-container" ref={containerRef} onScroll={handleScroll}>
        {logs.length === 0 ? (
          <p className="no-logs">Waiting for simulation events...</p>
        ) : (
          logs.map((log, index) => (
            <div key={index} className={`log-entry ${getLevelClass(log.level)}`}>
              <span className="log-time">{formatTime(log.timestamp)}</span>
              <span className="log-message">{log.message}</span>
            </div>
          ))
        )}
      </div>
    </div>
  );
}
