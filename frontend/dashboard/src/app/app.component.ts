import { Component, OnInit, OnDestroy, signal, computed } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { DashboardService } from './services/dashboard.service';
import { AiEvent, AnimatingEvent } from './models/dashboard.models';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, DatePipe],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent implements OnInit, OnDestroy {
  currentTime = signal<Date>(new Date());
  private timeInterval: ReturnType<typeof setInterval> | null = null;

  readonly departmentPositions: { [key: string]: { x: number; y: number; brainX: number; brainY: number } } = {
    'operations': { x: 90, y: 450, brainX: 180, brainY: 200 },
    'clients': { x: 250, y: 450, brainX: 320, brainY: 320 },
    'investment': { x: 410, y: 450, brainX: 370, brainY: 140 },
    'other': { x: 570, y: 450, brainX: 520, brainY: 220 }
  };

  constructor(public dashboardService: DashboardService) {}

  ngOnInit(): void {
    this.dashboardService.initialize();
    this.timeInterval = setInterval(() => {
      this.currentTime.set(new Date());
    }, 1000);
  }

  ngOnDestroy(): void {
    this.dashboardService.destroy();
    if (this.timeInterval) {
      clearInterval(this.timeInterval);
    }
  }

  getMaxAppCalls(): number {
    const stats = this.dashboardService.appStats();
    return Math.max(...stats.map(s => s.callsToday), 1);
  }

  getMaxDeptCalls(): number {
    const counts = this.dashboardService.departmentCounts();
    return Math.max(...Object.values(counts), 1);
  }

  getDepartmentEntries(): { deptId: string; displayName: string; color: string; count: number }[] {
    const counts = this.dashboardService.departmentCounts();
    const depts = [
      { deptId: 'operations', displayName: 'Operations', color: '#f97316' },
      { deptId: 'clients', displayName: 'Clients', color: '#3b82f6' },
      { deptId: 'investment', displayName: 'Investment', color: '#a855f7' },
      { deptId: 'other', displayName: 'Other', color: '#22c55e' }
    ];
    return depts
      .map(d => ({ ...d, count: counts[d.deptId] || 0 }))
      .sort((a, b) => b.count - a.count);
  }

  getStickPeopleCount(deptId: string): number[] {
    const uniqueUsers = this.dashboardService.uniqueUsersPerDepartment();
    const count = Math.min(uniqueUsers[deptId] || 0, 50);
    return Array(count).fill(0).map((_, i) => i);
  }

  getStickPersonPosition(index: number, total: number): { x: number; y: number } {
    const maxPerRow = 10;
    const row = Math.floor(index / maxPerRow);
    const col = index % maxPerRow;
    const rowCount = Math.min(total - row * maxPerRow, maxPerRow);
    const offsetX = (maxPerRow - rowCount) * 6;
    return {
      x: offsetX + col * 12,
      y: -row * 20
    };
  }

  isUserHighlighted(deptId: string, index: number): boolean {
    const animating = this.dashboardService.animatingEvents();
    return animating.some(e => 
      e.event.department === deptId && 
      e.phase === 'user-highlight' &&
      index === 0
    );
  }

  isBrainGlowing(deptId: string): boolean {
    const animating = this.dashboardService.animatingEvents();
    return animating.some(e => 
      e.event.department === deptId && 
      (e.phase === 'brain-glow' || e.phase === 'pulse-to-brain')
    );
  }

  getPulsePath(event: AnimatingEvent): string {
    const dept = event.event.department;
    const pos = this.departmentPositions[dept] || this.departmentPositions['other'];
    
    if (event.phase === 'pulse-to-brain') {
      return `M ${pos.x + 40} ${pos.y} Q ${(pos.x + pos.brainX) / 2} ${(pos.y + pos.brainY) / 2 - 50} ${pos.brainX} ${pos.brainY}`;
    } else if (event.phase === 'pulse-to-stream') {
      return `M ${pos.brainX} ${pos.brainY} Q ${(pos.brainX + 700) / 2} ${pos.brainY - 50} 700 ${pos.brainY}`;
    }
    return '';
  }

  getPulsePosition(event: AnimatingEvent): { x: number; y: number } | null {
    const dept = event.event.department;
    const pos = this.departmentPositions[dept] || this.departmentPositions['other'];
    
    if (event.phase === 'pulse-to-brain') {
      return { x: pos.brainX, y: pos.brainY };
    } else if (event.phase === 'pulse-to-stream') {
      return { x: 700, y: pos.brainY };
    }
    return null;
  }

  shouldShowPulse(event: AnimatingEvent): boolean {
    return event.phase === 'pulse-to-brain' || event.phase === 'pulse-to-stream';
  }

  isEventNew(event: AiEvent): boolean {
    const animating = this.dashboardService.animatingEvents();
    return animating.some(e => e.event.id === event.id && e.phase === 'list-insert');
  }

  formatDuration(ms: number): string {
    if (ms === 0) return '-';
    return (ms / 1000).toFixed(1) + 's';
  }

  formatTokens(tokens: number): string {
    if (tokens === 0) return '-';
    if (tokens >= 1000) return (tokens / 1000).toFixed(1) + 'k';
    return tokens.toString();
  }

  trackByEventId(index: number, event: AiEvent): string {
    return event.id;
  }

  trackByAppId(index: number, app: { appId: string }): string {
    return app.appId;
  }

  trackByDeptId(index: number, dept: { deptId: string }): string {
    return dept.deptId;
  }

  trackByUserName(index: number, user: { userDisplayName: string }): string {
    return user.userDisplayName;
  }
}
