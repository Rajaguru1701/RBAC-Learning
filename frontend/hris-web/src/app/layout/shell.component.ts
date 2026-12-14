import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { ToastService } from '../core/auth/toast.service';

interface MenuItem {
  label: string;
  link: string;
  perm: string | null;
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="layout">
      <aside class="sidebar">
        <div class="brand">
          <div class="brand-title">HRIS RBAC</div>
          <div class="brand-sub">Permission + Scope</div>
        </div>

        <nav class="nav">
          @for (item of visibleMenu(); track item.link) {
            <a
              [routerLink]="item.link"
              routerLinkActive="active"
              [routerLinkActiveOptions]="{ exact: item.link === '/' }"
              class="nav-link"
            >
              {{ item.label }}
            </a>
          }
        </nav>

        <div class="sidebar-footer">
          <div style="font-size:12px;font-weight:600;color:#fff;">{{ auth.me()?.fullName }}</div>
          <div style="font-size:11px;color:#94a3b8;margin-bottom:8px;">{{ auth.me()?.email }}</div>
          <div style="display:flex;gap:6px;">
            <button type="button" class="btn btn-sm" (click)="refreshAuth()" style="flex:1;justify-content:center;">
              Refresh
            </button>
            <button type="button" class="btn btn-sm" (click)="auth.logout()" style="flex:1;justify-content:center;">
              Logout
            </button>
          </div>
        </div>
      </aside>

      <main class="main">
        <div class="toast-stack">
          @for (t of toast.messages(); track t.id) {
            <div class="toast" [class.toast-error]="t.type === 'error'" [class.toast-success]="t.type === 'success'">
              <span>{{ t.text }}</span>
              <button type="button" class="toast-close" (click)="toast.dismiss(t.id)">×</button>
            </div>
          }
        </div>
        <router-outlet />
      </main>
    </div>
  `,
  styles: [`
    .layout {
      display: flex;
      min-height: 100vh;
    }
    .sidebar {
      width: 240px;
      background: var(--sidebar-bg);
      color: var(--sidebar-text);
      display: flex;
      flex-direction: column;
      padding: 18px 14px;
      flex-shrink: 0;
    }
    .brand {
      padding: 0 8px 16px;
      border-bottom: 1px solid #1e293b;
      margin-bottom: 12px;
    }
    .brand-title {
      color: #ffffff;
      font-size: 16px;
      font-weight: 700;
    }
    .brand-sub {
      color: #94a3b8;
      font-size: 11px;
    }
    .nav {
      display: flex;
      flex-direction: column;
      gap: 4px;
      flex: 1;
    }
    .nav-link {
      padding: 9px 12px;
      border-radius: 6px;
      color: var(--sidebar-text);
      text-decoration: none;
      font-size: 13px;
      font-weight: 500;
    }
    .nav-link:hover {
      background: #1e293b;
      color: #ffffff;
    }
    .nav-link.active {
      background: var(--primary);
      color: #ffffff;
    }
    .sidebar-footer {
      border-top: 1px solid #1e293b;
      padding-top: 12px;
    }
    .main {
      flex: 1;
      padding: 24px 28px;
      overflow-x: auto;
    }
    .toast-stack {
      position: fixed;
      top: 16px;
      right: 16px;
      display: flex;
      flex-direction: column;
      gap: 8px;
      z-index: 100;
    }
    .toast {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 10px 14px;
      border-radius: 8px;
      background: #0f172a;
      color: #ffffff;
      font-size: 13px;
      box-shadow: 0 8px 20px rgba(0,0,0,0.2);
    }
    .toast-error {
      background: #b91c1c;
    }
    .toast-success {
      background: #15803d;
    }
    .toast-close {
      background: transparent;
      border: none;
      color: inherit;
      font-size: 16px;
      cursor: pointer;
    }
  `]
})
export class ShellComponent {
  auth = inject(AuthService);
  toast = inject(ToastService);

  private menu: MenuItem[] = [
    { label: 'Dashboard', link: '/', perm: null },
    { label: 'My Profile', link: '/me', perm: 'employee.view-own' },
    { label: 'Companies', link: '/companies', perm: 'company.view' },
    { label: 'Branches', link: '/branches', perm: 'branch.view' },
    { label: 'Departments', link: '/departments', perm: 'department.view' },
    { label: 'Employees', link: '/employees', perm: 'employee.view' },
    { label: 'Users & Roles', link: '/users', perm: 'user.view' },
    { label: 'Role Matrix', link: '/roles', perm: 'user.view' },
    { label: 'Audit Log', link: '/audit', perm: 'audit.view' }
  ];

  visibleMenu = computed(() =>
    this.menu.filter(m => !m.perm || this.auth.has(m.perm))
  );

  refreshAuth(): void {
    this.auth.load().subscribe(() => {
      this.toast.info('Permissions refreshed from server.');
    });
  }
}
