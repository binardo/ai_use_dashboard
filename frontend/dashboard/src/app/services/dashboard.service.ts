import { Injectable, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { 
  AiEvent, 
  AggregatesResponse, 
  ConfigResponse, 
  AnimatingEvent,
  AnimationPhase 
} from '../models/dashboard.models';

@Injectable({
  providedIn: 'root'
})
export class DashboardService {
  private apiUrl = 'http://localhost:5000';
  
  private _aggregates = signal<AggregatesResponse | null>(null);
  private _config = signal<ConfigResponse | null>(null);
  private _recentEvents = signal<AiEvent[]>([]);
  private _animatingEvents = signal<AnimatingEvent[]>([]);
  private _connectionStatus = signal<string>('connecting');
  private _initialDataLoaded = signal<boolean>(false);
  
  private eventSource: EventSource | null = null;
  private pollInterval: ReturnType<typeof setInterval> | null = null;

  readonly aggregates = this._aggregates.asReadonly();
  readonly config = this._config.asReadonly();
  readonly recentEvents = this._recentEvents.asReadonly();
  readonly animatingEvents = this._animatingEvents.asReadonly();
  readonly connectionStatus = this._connectionStatus.asReadonly();
  readonly initialDataLoaded = this._initialDataLoaded.asReadonly();

  readonly totalCalls = computed(() => this._aggregates()?.totalCallsToday ?? 0);
  readonly topUsers = computed(() => this._aggregates()?.topUsers ?? []);
  readonly appStats = computed(() => this._aggregates()?.appStats ?? []);
  readonly departmentCounts = computed(() => this._aggregates()?.departmentCounts ?? {});
  readonly uniqueUsersPerDepartment = computed(() => this._aggregates()?.uniqueUsersPerDepartment ?? {});
  readonly dataMode = computed(() => this._aggregates()?.dataMode ?? 'Unknown');

  constructor(private http: HttpClient) {}

  initialize(): void {
    this.loadConfig();
    this.loadAggregates();
    this.startPolling();
    this.connectToEventStream();
  }

  private loadConfig(): void {
    this.http.get<ConfigResponse>(`${this.apiUrl}/api/config`).subscribe({
      next: (config) => this._config.set(config),
      error: (err) => console.error('Failed to load config:', err)
    });
  }

  loadAggregates(): void {
    this.http.get<AggregatesResponse>(`${this.apiUrl}/api/aggregates`).subscribe({
      next: (aggregates) => {
        this._aggregates.set(aggregates);
        this._initialDataLoaded.set(aggregates.initialDataLoaded);
      },
      error: (err) => console.error('Failed to load aggregates:', err)
    });
  }

  private startPolling(): void {
    const pollFn = () => {
      const interval = this._initialDataLoaded() ? 5000 : 1000;
      this.pollInterval = setTimeout(() => {
        this.loadAggregates();
        pollFn();
      }, interval);
    };
    pollFn();
  }

  private connectToEventStream(): void {
    if (this.eventSource) {
      this.eventSource.close();
    }

    this._connectionStatus.set('connecting');
    this.eventSource = new EventSource(`${this.apiUrl}/api/events/stream`);

    this.eventSource.onopen = () => {
      this._connectionStatus.set('connected');
    };

    this.eventSource.onmessage = (event) => {
      try {
        const aiEvent: AiEvent = JSON.parse(event.data);
        this.handleNewEvent(aiEvent);
      } catch (err) {
        console.error('Failed to parse event:', err);
      }
    };

    this.eventSource.onerror = () => {
      this._connectionStatus.set('reconnecting');
      this.eventSource?.close();
      setTimeout(() => this.connectToEventStream(), 2000);
    };
  }

  private handleNewEvent(event: AiEvent): void {
    const animatingEvent: AnimatingEvent = {
      event,
      phase: 'user-highlight',
      startTime: Date.now()
    };

    this._animatingEvents.update(events => [...events, animatingEvent]);
    this.runAnimationSequence(animatingEvent);
  }

  private async runAnimationSequence(animatingEvent: AnimatingEvent): Promise<void> {
    const phases: { phase: AnimationPhase; duration: number }[] = [
      { phase: 'user-highlight', duration: 300 },
      { phase: 'pulse-to-brain', duration: 400 },
      { phase: 'brain-glow', duration: 400 },
      { phase: 'pulse-to-stream', duration: 500 },
      { phase: 'list-insert', duration: 400 }
    ];

    for (const { phase, duration } of phases) {
      this._animatingEvents.update(events =>
        events.map(e =>
          e.event.id === animatingEvent.event.id
            ? { ...e, phase }
            : e
        )
      );
      await this.delay(duration);
    }

    this._recentEvents.update(events => {
      const newEvents = [animatingEvent.event, ...events];
      return newEvents.slice(0, 50);
    });

    this._animatingEvents.update(events =>
      events.filter(e => e.event.id !== animatingEvent.event.id)
    );
  }

  private delay(ms: number): Promise<void> {
    return new Promise(resolve => setTimeout(resolve, ms));
  }

  getDepartmentColor(deptId: string): string {
    const colors: { [key: string]: string } = {
      'operations': '#f97316',
      'clients': '#3b82f6',
      'investment': '#a855f7',
      'other': '#22c55e'
    };
    return colors[deptId] || colors['other'];
  }

  getAppColor(appId: string): string {
    const colors: { [key: string]: string } = {
      'chatgpt': '#2dd4bf',
      'sidekick': '#42a1ad',
      'cursor': '#60a5fa',
      'vscode': '#818cf8',
      'aiplayground': '#a78bfa',
      'perplexity': '#c084fc'
    };
    return colors[appId] || '#888888';
  }

  getUserInitials(name: string): string {
    return name
      .split(' ')
      .map(part => part[0])
      .join('')
      .toUpperCase()
      .slice(0, 2);
  }

  destroy(): void {
    if (this.eventSource) {
      this.eventSource.close();
    }
    if (this.pollInterval) {
      clearTimeout(this.pollInterval);
    }
  }
}
