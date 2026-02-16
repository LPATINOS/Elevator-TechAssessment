export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresIn: number;
}

export interface ElevatorStatus {
  id: number;
  currentFloor: number;
  direction: string;
  state: string;
  passengerCount: number;
  destinations: number[];
}

export interface ElevatorSystemStatus {
  totalElevators: number;
  idleElevators: number;
  activeElevators: number;
  pendingCalls: number;
  elevators: ElevatorStatus[];
}

export interface ElevatorCall {
  id: string;
  originFloor: number;
  destinationFloor: number;
  requestedAt: string;
  assignedElevatorId?: number;
  isPickedUp: boolean;
  isCompleted: boolean;
}

export interface CallRequest {
  fromFloor: number;
  toFloor: number;
}
