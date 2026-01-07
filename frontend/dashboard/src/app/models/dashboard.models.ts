export interface AiEvent {
  id: string;
  timestamp: string;
  userName: string;
  department: string;
  appId: string;
  appDisplayName: string;
  model: string;
  tokensIn: number;
  tokensOut: number;
  durationMs: number;
}

export interface AppConfig {
  appId: string;
  displayName: string;
  color: string;
}

export interface DepartmentConfig {
  deptId: string;
  displayName: string;
  color: string;
}

export interface AppStats {
  appId: string;
  displayName: string;
  color: string;
  callsToday: number;
}

export interface UserStats {
  userDisplayName: string;
  callsToday: number;
  tokensInToday: number;
  tokensOutToday: number;
  department: string;
}

export interface AggregatesResponse {
  totalCallsToday: number;
  appStats: AppStats[];
  topUsers: UserStats[];
  departmentCounts: { [key: string]: number };
  uniqueUsersPerDepartment: { [key: string]: number };
  connectionStatus: string;
  dataMode: string;
  initialDataLoaded: boolean;
}

export interface ConfigResponse {
  departments: DepartmentConfig[];
  apps: AppConfig[];
}

export type AnimationPhase = 
  | 'idle'
  | 'user-highlight'
  | 'pulse-to-brain'
  | 'brain-glow'
  | 'pulse-to-stream'
  | 'list-insert'
  | 'complete';

export interface AnimatingEvent {
  event: AiEvent;
  phase: AnimationPhase;
  startTime: number;
  pulsePosition?: { x: number; y: number };
}
