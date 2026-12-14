import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/auth/toast.service';
import { HasPermissionDirective } from '../../core/directives/has-permission.directive';
import { Branch, Company, Department, Employee, RoleDto, UserDto, UserRoleDto } from '../../core/models/hris.models';
import { HrisApiService } from '../../core/services/hris-api.service';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [FormsModule, HasPermissionDirective],
  template: `
    <div class="page-header">
      <div>
        <h1>Users &amp; Role Assignments</h1>
        <p class="page-subtitle">User → Role + Scope (Part 6.2 &amp; 6.3)</p>
      </div>
      <button *hasPermission="'user.manage'" type="button" class="btn btn-primary" (click)="openNewUser()">
        + New User
      </button>
    </div>

    <div class="card">
      <table>
        <thead>
          <tr>
            <th>User</th>
            <th>Assigned Roles &amp; Scopes</th>
            <th>Status</th>
            <th *hasPermission="'role.assign'">Action</th>
          </tr>
        </thead>
        <tbody>
          @for (u of users(); track u.id) {
            <tr>
              <td>
                <div><strong>{{ u.fullName }}</strong></div>
                <div style="font-size:12px;color:var(--muted);">{{ u.email }}</div>
              </td>
              <td>
                <div style="display:flex;flex-wrap:wrap;gap:6px;">
                  @for (r of u.roles; track r.id) {
                    <span class="badge badge-role" style="display:inline-flex;align-items:center;gap:6px;">
                      <span>{{ r.roleName }} · {{ formatScope(r) }}</span>
                      @if (canRemoveRole(r.roleName)) {
                        <button
                          type="button"
                          title="Remove role"
                          (click)="removeRole(u.id, r.id)"
                          style="border:none;background:transparent;color:#1e40af;cursor:pointer;font-weight:700;padding:0;"
                        >
                          ×
                        </button>
                      }
                    </span>
                  } @empty {
                    <span class="page-subtitle">No roles assigned</span>
                  }
                </div>
              </td>
              <td>
                <span class="badge" [class.badge-active]="u.isActive" [class.badge-inactive]="!u.isActive">
                  {{ u.isActive ? 'Active' : 'Inactive' }}
                </span>
              </td>
              <td *hasPermission="'role.assign'">
                <button type="button" class="btn btn-sm" (click)="openAssign(u)">Assign Role</button>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="4" class="page-subtitle">No users in your scope.</td></tr>
          }
        </tbody>
      </table>
    </div>

    @if (showNewUserModal()) {
      <div class="modal-backdrop">
        <div class="modal">
          <h3 style="margin:0 0 14px;">New User</h3>
          <form (ngSubmit)="createUser()" class="form-grid">
            <div class="form-field">
              <label>Link Employee (optional for admins, required for branch scope)</label>
              <select [(ngModel)]="newUser.employeeId" name="employeeId" (ngModelChange)="onEmployeeSelected($event)">
                <option value="">-- None (Standalone Admin) --</option>
                @for (e of employees(); track e.id) {
                  <option [value]="e.id">{{ e.fullName }} ({{ e.employeeCode }} · {{ e.branchName }})</option>
                }
              </select>
            </div>
            <div class="form-field">
              <label>Full Name</label>
              <input [(ngModel)]="newUser.fullName" name="fullName" required />
            </div>
            <div class="form-field">
              <label>Email</label>
              <input type="email" [(ngModel)]="newUser.email" name="email" required />
            </div>
            <div class="form-field">
              <label>Password</label>
              <input type="password" [(ngModel)]="newUser.password" name="password" required />
            </div>
            <div class="modal-actions">
              <button type="button" class="btn" (click)="showNewUserModal.set(false)">Cancel</button>
              <button type="submit" class="btn btn-primary">Create User</button>
            </div>
          </form>
        </div>
      </div>
    }

    @if (assignTarget(); as target) {
      <div class="modal-backdrop">
        <div class="modal">
          <h3 style="margin:0 0 14px;">Assign Role to {{ target.fullName }}</h3>
          <form (ngSubmit)="submitAssign()" class="form-grid">
            <div class="form-field">
              <label>1. Role (only roles lower than yours)</label>
              <select [ngModel]="selectedRoleId()" (ngModelChange)="onRoleChange($event)" name="roleId" required>
                @for (r of assignableRoles(); track r.id) {
                  <option [ngValue]="r.id">{{ r.name }} ({{ r.scopeLevel }})</option>
                }
              </select>
            </div>

            @if (scopeFields().includes('company')) {
              <div class="form-field">
                <label>2. Company Scope</label>
                <select [(ngModel)]="assignForm.companyId" name="companyId" required>
                  <option value="">-- Select Company --</option>
                  @for (c of companies(); track c.id) {
                    <option [value]="c.id">{{ c.name }}</option>
                  }
                </select>
              </div>
            }

            @if (scopeFields().includes('branch')) {
              <div class="form-field">
                <label>2. Branch Scope</label>
                <select [(ngModel)]="assignForm.branchId" (ngModelChange)="onBranchChange($event)" name="branchId" required>
                  <option value="">-- Select Branch --</option>
                  @for (b of branches(); track b.id) {
                    <option [value]="b.id">{{ b.name }} ({{ b.companyName }})</option>
                  }
                </select>
              </div>
            }

            @if (scopeFields().includes('department')) {
              <div class="form-field">
                <label>3. Department Scope</label>
                <select [(ngModel)]="assignForm.departmentId" name="departmentId" required>
                  <option value="">-- Select Department --</option>
                  @for (d of filteredDepartments(); track d.id) {
                    <option [value]="d.id">{{ d.name }}</option>
                  }
                </select>
              </div>
            }

            @if (selectedRole(); as role) {
              <div class="info-banner">
                <strong>This role can:</strong> {{ role.permissions.join(', ') }}
              </div>
            }

            <div class="modal-actions">
              <button type="button" class="btn" (click)="assignTarget.set(null)">Cancel</button>
              <button type="submit" class="btn btn-primary">Assign</button>
            </div>
          </form>
        </div>
      </div>
    }
  `
})
export class UsersComponent implements OnInit {
  private api = inject(HrisApiService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);

  users = signal<UserDto[]>([]);
  assignableRoles = signal<RoleDto[]>([]);
  companies = signal<Company[]>([]);
  branches = signal<Branch[]>([]);
  departments = signal<Department[]>([]);
  employees = signal<Employee[]>([]);

  showNewUserModal = signal(false);
  newUser = { employeeId: '', fullName: '', email: '', password: 'Password@123' };

  assignTarget = signal<UserDto | null>(null);
  selectedRoleId = signal<number | null>(null);
  assignForm = { companyId: '', branchId: '', departmentId: '' };

  selectedRole = computed(() =>
    this.assignableRoles().find(r => r.id === this.selectedRoleId()) ?? null
  );

  scopeFields = computed<string[]>(() => {
    switch (this.selectedRole()?.name) {
      case 'COMPANY_ADMIN':
        return ['company'];
      case 'BRANCH_ADMIN':
        return ['branch'];
      case 'DEPARTMENT_MANAGER':
        return ['branch', 'department'];
      default:
        return [];
    }
  });

  filteredDepartments = computed(() =>
    this.departments().filter(d => !this.assignForm.branchId || d.branchId === this.assignForm.branchId)
  );

  ngOnInit(): void {
    this.loadUsers();
    if (this.auth.has('role.assign')) {
      this.api.getAssignableRoles().subscribe(r => this.assignableRoles.set(r));
    }
    if (this.auth.has('company.view')) {
      this.api.getCompanies().subscribe(c => this.companies.set(c));
    }
    if (this.auth.has('branch.view')) {
      this.api.getBranches().subscribe(b => this.branches.set(b));
    }
    if (this.auth.has('department.view')) {
      this.api.getDepartments().subscribe(d => this.departments.set(d));
    }
    if (this.auth.has('employee.view')) {
      this.api.getEmployees().subscribe(e => this.employees.set(e));
    }
  }

  loadUsers(): void {
    this.api.getUsers().subscribe(data => this.users.set(data));
  }

  formatScope(r: UserRoleDto): string {
    if (r.scopeLevel === 'Global') return 'Global';
    const parts = [r.departmentName, r.branchName, r.companyName].filter(Boolean);
    return parts.length ? parts.join(', ') : r.scopeLevel;
  }

  canRemoveRole(roleName: string): boolean {
    if (!this.auth.has('role.assign')) return false;
    return this.assignableRoles().some(r => r.name === roleName);
  }

  openNewUser(): void {
    this.newUser = { employeeId: '', fullName: '', email: '', password: 'Password@123' };
    this.showNewUserModal.set(true);
  }

  onEmployeeSelected(empId: string): void {
    const emp = this.employees().find(e => e.id === empId);
    if (emp) {
      this.newUser.fullName = emp.fullName;
      this.newUser.email = emp.email;
    }
  }

  createUser(): void {
    this.api
      .createUser({
        email: this.newUser.email,
        fullName: this.newUser.fullName,
        password: this.newUser.password,
        employeeId: this.newUser.employeeId || null
      })
      .subscribe({
        next: () => {
          this.toast.success('User created.');
          this.showNewUserModal.set(false);
          this.loadUsers();
        },
        error: err => this.toast.error(err.error?.message || 'Failed to create user.')
      });
  }

  openAssign(user: UserDto): void {
    this.assignTarget.set(user);
    const firstRole = this.assignableRoles()[0] ?? null;
    this.selectedRoleId.set(firstRole?.id ?? null);
    this.assignForm = {
      companyId: this.companies()[0]?.id ?? '',
      branchId: this.branches()[0]?.id ?? '',
      departmentId: ''
    };
  }

  onRoleChange(roleId: number): void {
    this.selectedRoleId.set(roleId);
    this.assignForm.departmentId = '';
  }

  onBranchChange(branchId: string): void {
    this.assignForm.branchId = branchId;
    this.assignForm.departmentId = '';
  }

  submitAssign(): void {
    const target = this.assignTarget();
    const role = this.selectedRole();
    if (!target || !role) return;

    const fields = this.scopeFields();
    this.api
      .assignRole(target.id, {
        roleId: role.id,
        companyId: fields.includes('company') ? this.assignForm.companyId || null : null,
        branchId: fields.includes('branch') && !fields.includes('department') ? this.assignForm.branchId || null : null,
        departmentId: fields.includes('department') ? this.assignForm.departmentId || null : null
      })
      .subscribe({
        next: () => {
          this.toast.success(`Assigned ${role.name} to ${target.fullName}.`);
          this.assignTarget.set(null);
          this.loadUsers();
        },
        error: err => this.toast.error(err.error?.message || 'Role assignment failed.')
      });
  }

  removeRole(userId: string, userRoleId: string): void {
    this.api.removeRole(userId, userRoleId).subscribe({
      next: () => {
        this.toast.success('Role removed.');
        this.loadUsers();
      },
      error: err => this.toast.error(err.error?.message || 'Failed to remove role.')
    });
  }
}
