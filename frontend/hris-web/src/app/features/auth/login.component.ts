import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

interface DemoAccount {
  label: string;
  role: string;
  scope: string;
  email: string;
}

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="login-wrap">
      <div class="card login-card">
        <h1 style="margin:0 0 4px;font-size:22px;">HRIS RBAC Portal</h1>
        <p class="page-subtitle" style="margin-bottom:18px;">
          Role-Based + Scope-Based Access Control Demo
        </p>

        <form (ngSubmit)="submit()" class="form-grid">
          <div class="form-field">
            <label>Email</label>
            <input type="email" [(ngModel)]="email" name="email" required placeholder="user@acme.com" />
          </div>
          <div class="form-field">
            <label>Password</label>
            <input type="password" [(ngModel)]="password" name="password" required />
          </div>
          @if (error()) {
            <div class="error-text">{{ error() }}</div>
          }
          <button type="submit" class="btn btn-primary" [disabled]="loading()" style="justify-content:center;">
            {{ loading() ? 'Signing in...' : 'Sign In' }}
          </button>
        </form>

        <div class="demo-box">
          <div style="font-size:12px;font-weight:600;margin-bottom:8px;color:#334155;">
            Quick Demo Logins (password: <code>Password&#64;123</code>)
          </div>
          <div class="demo-grid">
            @for (acc of demoAccounts; track acc.email) {
              <button type="button" class="demo-btn" (click)="fillDemo(acc.email)">
                <strong>{{ acc.label }}</strong>
                <span>{{ acc.role }} · {{ acc.scope }}</span>
              </button>
            }
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .login-wrap {
      min-height: 100vh;
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 20px;
      background: linear-gradient(135deg, #0f172a 0%, #1e293b 100%);
    }
    .login-card {
      width: 100%;
      max-width: 460px;
    }
    .demo-box {
      margin-top: 20px;
      padding-top: 16px;
      border-top: 1px solid var(--border);
    }
    .demo-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 8px;
    }
    .demo-btn {
      text-align: left;
      padding: 8px 10px;
      border: 1px solid var(--border);
      border-radius: 6px;
      background: #f8fafc;
      cursor: pointer;
      display: flex;
      flex-direction: column;
      gap: 2px;
      font-size: 12px;
    }
    .demo-btn:hover {
      border-color: var(--primary);
      background: #eff6ff;
    }
    .demo-btn span {
      color: var(--muted);
      font-size: 11px;
    }
  `]
})
export class LoginComponent {
  private auth = inject(AuthService);
  private router = inject(Router);

  email = '';
  password = 'Password@123';
  loading = signal(false);
  error = signal('');

  demoAccounts: DemoAccount[] = [
    { label: 'root@platform.com', role: 'SUPER_ADMIN', scope: 'Global', email: 'root@platform.com' },
    { label: 'ceo@acme.com', role: 'COMPANY_ADMIN', scope: 'ACME Corp', email: 'ceo@acme.com' },
    { label: 'ravi@acme.com', role: 'BRANCH_ADMIN', scope: 'Chennai', email: 'ravi@acme.com' },
    { label: 'priya@acme.com', role: 'DEPARTMENT_MANAGER', scope: 'IT, Chennai', email: 'priya@acme.com' },
    { label: 'arun@acme.com', role: 'EMPLOYEE', scope: 'Self', email: 'arun@acme.com' },
    { label: 'admin@globex.com', role: 'COMPANY_ADMIN', scope: 'Globex Inc', email: 'admin@globex.com' }
  ];

  fillDemo(email: string): void {
    this.email = email;
    this.password = 'Password@123';
    this.submit();
  }

  submit(): void {
    this.error.set('');
    this.loading.set(true);
    this.auth.login(this.email, this.password).subscribe({
      next: me => {
        this.loading.set(false);
        if (me) {
          this.router.navigate(['/']);
        } else {
          this.error.set('Could not load user profile.');
        }
      },
      error: err => {
        this.loading.set(false);
        this.error.set(err.error?.message || 'Invalid email or password.');
      }
    });
  }
}
