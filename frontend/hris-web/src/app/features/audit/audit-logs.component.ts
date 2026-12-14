import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { AuditLogDto } from '../../core/models/hris.models';
import { HrisApiService } from '../../core/services/hris-api.service';

@Component({
  selector: 'app-audit-logs',
  standalone: true,
  imports: [DatePipe],
  template: `
    <div class="page-header">
      <div>
        <h1>RBAC Audit Log</h1>
        <p class="page-subtitle">Tracks every role assignment and removal (scoped by company)</p>
      </div>
    </div>

    <div class="card">
      <table>
        <thead>
          <tr>
            <th>Timestamp</th>
            <th>Action</th>
            <th>Actor</th>
            <th>Target User</th>
            <th>Role</th>
            <th>Scope</th>
          </tr>
        </thead>
        <tbody>
          @for (log of logs(); track log.id) {
            <tr>
              <td style="font-size:12px;">{{ log.createdAt | date: 'medium' }}</td>
              <td>
                <span class="badge" [class.badge-active]="log.action === 'ROLE_ASSIGNED'" [class.badge-inactive]="log.action === 'ROLE_REMOVED'">
                  {{ log.action }}
                </span>
              </td>
              <td>{{ log.actorEmail }}</td>
              <td>{{ log.targetEmail }}</td>
              <td><span class="badge badge-role">{{ log.roleName }}</span></td>
              <td style="font-size:12px;">{{ formatScope(log) }}</td>
            </tr>
          } @empty {
            <tr><td colspan="6" class="page-subtitle">No audit events recorded yet.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class AuditLogsComponent implements OnInit {
  private api = inject(HrisApiService);
  logs = signal<AuditLogDto[]>([]);

  ngOnInit(): void {
    this.api.getAuditLogs().subscribe(data => this.logs.set(data));
  }

  formatScope(log: AuditLogDto): string {
    const parts = [log.departmentName, log.branchName, log.companyName].filter(Boolean);
    return parts.length ? parts.join(', ') : 'Global / Self';
  }
}
