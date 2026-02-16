import axios from 'axios';
import type { AxiosInstance } from 'axios';
import type {
  LoginRequest,
  LoginResponse,
  ElevatorSystemStatus,
  ElevatorStatus,
  ElevatorCall,
  CallRequest,
} from '../types';

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000';
const TOKEN_KEY = 'elevator_jwt_token';

const api: AxiosInstance = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request interceptor to add JWT token
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem(TOKEN_KEY);
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Response interceptor for handling auth errors
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem(TOKEN_KEY);
      window.location.href = '/';
    }
    return Promise.reject(error);
  }
);

// Auth API
export const authApi = {
  login: async (credentials: LoginRequest): Promise<LoginResponse> => {
    const response = await api.post<LoginResponse>('/api/auth/login', credentials);
    return response.data;
  },
};

// Elevator API
export const elevatorApi = {
  getSystemStatus: async (): Promise<ElevatorSystemStatus> => {
    const response = await api.get<ElevatorSystemStatus>('/api/elevators/');
    return response.data;
  },

  getElevatorStatus: async (id: number): Promise<ElevatorStatus> => {
    const response = await api.get<ElevatorStatus>(`/api/elevators/${id}`);
    return response.data;
  },
};

// Call API
export const callApi = {
  requestElevator: async (request: CallRequest): Promise<ElevatorCall> => {
    const response = await api.post<ElevatorCall>('/api/calls/', request);
    return response.data;
  },

  getPendingCalls: async (): Promise<ElevatorCall[]> => {
    const response = await api.get<ElevatorCall[]>('/api/calls/pending');
    return response.data;
  },

  getCallHistory: async (from?: Date, to?: Date): Promise<ElevatorCall[]> => {
    const params = new URLSearchParams();
    if (from) params.append('from', from.toISOString());
    if (to) params.append('to', to.toISOString());
    const response = await api.get<ElevatorCall[]>(`/api/calls/history?${params}`);
    return response.data;
  },
};

// Logs API
export interface LogEntry {
  timestamp: string;
  message: string;
  level: string;
}

export const logsApi = {
  getLogs: async (count: number = 50): Promise<LogEntry[]> => {
    const response = await api.get<LogEntry[]>(`/api/logs?count=${count}`);
    return response.data;
  },
};

// Simulation API
export interface SimulationStatus {
  randomCallsEnabled: boolean;
}

export const simulationApi = {
  getStatus: async (): Promise<SimulationStatus> => {
    const response = await api.get<SimulationStatus>('/api/simulation/status');
    return response.data;
  },

  toggle: async (): Promise<SimulationStatus> => {
    const response = await api.post<SimulationStatus>('/api/simulation/toggle');
    return response.data;
  },

  start: async (): Promise<SimulationStatus> => {
    const response = await api.post<SimulationStatus>('/api/simulation/start');
    return response.data;
  },

  stop: async (): Promise<SimulationStatus> => {
    const response = await api.post<SimulationStatus>('/api/simulation/stop');
    return response.data;
  },
};

export default api;
