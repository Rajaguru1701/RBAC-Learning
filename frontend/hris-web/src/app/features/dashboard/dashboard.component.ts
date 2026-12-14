import { Component, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  template: `
    <div class="page-header">
      <div>
        <h1>Welcome, {{ auth.me()?.fullName }}</h1>
        <p class="page-subtitle">Active roles, scopes, and permissions loaded from /api/auth/me</p>
      </div>
    </div>

    <div style="display:grid;grid-template-columns:1fr 1fr;gap:16px;">
      <div class="card">
        <h3 style="margin:0 0 12px;font-size:15px;">Your Assigned Roles &amp; Scopes</h3>
        @if (auth.me()?.roles?.length) {
          <div style="display:flex;flex-direction:column;gap:8px;">
            @for (r of auth.me()?.roles ?? []; track r.userRoleId) {
              <div style="padding:10px;border:1px solid var(--border);border-radius:6px;display:flex;justify-content:space-between;align-items:center;">
                <div>
                  <span class="badge badge-role">{{ r.role }}</span>
                  <span class="badge badge-scope" style="margin-left:6px;">{{ r.scopeLevel }}</span>
                </div>
                <div style="font-size:12px;color:var(--muted);">
                  {{ formatScope(r) }}
                </div>
              </div>
            }
          </div>
        } @else {
          <p class="page-subtitle">No roles assigned yet.</p>
        }
      </div>

      <div class="card">
        <h3 style="margin:0 0 12px;font-size:15px;">
          Granted Permissions ({{ auth.me()?.permissions?.length ?? 0 }})
        </h3>
        <div style="display:flex;flex-wrap:wrap;gap:6px;">
          @for (p of auth.me()?.permissions ?? []; track p) {
            <code style="background:#f1f5f9;padding:3px 8px;border-radius:4px;font-size:12px;">{{ p }}</code>
          }
        </div>
      </div>
    </div>
  `
})
export class DashboardComponent {
  auth = inject(AuthService);

  formatScope(r: {
    scopeLevel: string;
    companyName: string | null;
    branchName: string | null;
    departmentName: string | null;
  }): string {
    if (r.scopeLevel === 'Global') return 'All Companies';
    const parts = [r.departmentName, r.branchName, r.companyName].filter(Boolean);
    return parts.length ? parts.join(', ') : r.scopeLevel;
  }
}
