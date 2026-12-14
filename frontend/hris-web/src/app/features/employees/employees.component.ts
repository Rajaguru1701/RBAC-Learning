import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/auth/toast.service';
import { HasPermissionDirective } from '../../core/directives/has-permission.directive';
import { Department, Employee } from '../../core/models/hris.models';
import { HrisApiService } from '../../core/services/hris-api.service';

@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [FormsModule, HasPermissionDirective],
  template: `
    <div class="page-header">
      <div>
        <h1>Employees</h1>
        <p class="page-subtitle">Automatically filtered by your RBAC scope on the backend</p>
      </div>
      <button *hasPermission="'employee.manage'" type="button" class="btn btn-primary" (click)="openCreate()">
        + Add Employee
      </button>
    </div>

    <div class="card">
      <table>
        <thead>
          <tr>
            <th>Code</th>
            <th>Full Name</th>
            <th>Email</th>
            <th>Designation</th>
            <th>Department</th>
            <th>Branch</th>
            <th>Company</th>
            <th>Status</th>
            <th *hasPermission="'employee.manage'">Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (e of employees(); track e.id) {
            <tr>
              <td><code>{{ e.employeeCode }}</code></td>
              <td><strong>{{ e.fullName }}</strong></td>
              <td>{{ e.email }}</td>
              <td>{{ e.designation || '—' }}</td>
              <td>{{ e.departmentName }}</td>
              <td>{{ e.branchName }}</td>
              <td>{{ e.companyName }}</td>
              <td>
                <span class="badge" [class.badge-active]="e.isActive" [class.badge-inactive]="!e.isActive">
                  {{ e.isActive ? 'Active' : 'Disabled' }}
                </span>
              </td>
              <td *hasPermission="'employee.manage'">
                <button type="button" class="btn btn-sm" (click)="openEdit(e)">Edit</button>
                @if (e.isActive) {
                  <button type="button" class="btn btn-sm btn-danger" style="margin-left:6px;" (click)="disable(e.id)">
                    Disable
                  </button>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="9" class="page-subtitle">No employees in your scope.</td></tr>
          }
        </tbody>
      </table>
    </div>

    @if (showModal()) {
      <div class="modal-backdrop">
        <div class="modal">
          <h3 style="margin:0 0 14px;">{{ editingId() ? 'Edit Employee' : 'New Employee' }}</h3>
          <form (ngSubmit)="save()" class="form-grid">
            <div class="form-field">
              <label>Department</label>
              <select [(ngModel)]="form.departmentId" name="departmentId" required>
                @for (d of departments(); track d.id) {
                  <option [value]="d.id">{{ d.name }} — {{ d.branchName }} ({{ d.companyName }})</option>
                }
              </select>
            </div>
            <div class="form-field">
              <label>Employee Code</label>
              <input [(ngModel)]="form.employeeCode" name="employeeCode" required placeholder="EMP-099" />
            </div>
            <div class="form-field">
              <label>Full Name</label>
              <input [(ngModel)]="form.fullName" name="fullName" required />
            </div>
            <div class="form-field">
              <label>Email</label>
              <input type="email" [(ngModel)]="form.email" name="email" required />
            </div>
            <div class="form-field">
              <label>Designation</label>
              <input [(ngModel)]="form.designation" name="designation" />
            </div>
            @if (editingId()) {
              <label style="display:flex;align-items:center;gap:8px;font-size:13px;">
                <input type="checkbox" [(ngModel)]="form.isActive" name="isActive" /> Active
              </label>
            }
            <div class="modal-actions">
              <button type="button" class="btn" (click)="showModal.set(false)">Cancel</button>
              <button type="submit" class="btn btn-primary">Save</button>
            </div>
          </form>
        </div>
      </div>
    }
  `
})
export class EmployeesComponent implements OnInit {
  private api = inject(HrisApiService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);

  employees = signal<Employee[]>([]);
  departments = signal<Department[]>([]);
  showModal = signal(false);
  editingId = signal<string | null>(null);
  form = {
    departmentId: '',
    employeeCode: '',
    fullName: '',
    email: '',
    designation: '',
    isActive: true
  };

  ngOnInit(): void {
    this.load();
    if (this.auth.has('department.view')) {
      this.api.getDepartments().subscribe(d => this.departments.set(d));
    }
  }

  load(): void {
    this.api.getEmployees().subscribe(data => this.employees.set(data));
  }

  openCreate(): void {
    this.editingId.set(null);
    this.form = {
      departmentId: this.departments()[0]?.id ?? '',
      employeeCode: '',
      fullName: '',
      email: '',
      designation: '',
      isActive: true
    };
    this.showModal.set(true);
  }

  openEdit(e: Employee): void {
    this.editingId.set(e.id);
    this.form = {
      departmentId: e.departmentId,
      employeeCode: e.employeeCode,
      fullName: e.fullName,
      email: e.email,
      designation: e.designation ?? '',
      isActive: e.isActive
    };
    this.showModal.set(true);
  }

  save(): void {
    const id = this.editingId();
    if (id) {
      this.api
        .updateEmployee(id, {
          departmentId: this.form.departmentId,
          employeeCode: this.form.employeeCode,
          fullName: this.form.fullName,
          email: this.form.email,
          designation: this.form.designation || null,
          isActive: this.form.isActive
        })
        .subscribe({
          next: () => {
            this.toast.success('Employee updated.');
            this.showModal.set(false);
            this.load();
          },
          error: err => this.toast.error(err.error?.message || 'Failed to update employee.')
        });
    } else {
      this.api
        .createEmployee({
          departmentId: this.form.departmentId,
          employeeCode: this.form.employeeCode,
          fullName: this.form.fullName,
          email: this.form.email,
          designation: this.form.designation || null
        })
        .subscribe({
          next: () => {
            this.toast.success('Employee created.');
            this.showModal.set(false);
            this.load();
          },
          error: err => this.toast.error(err.error?.message || 'Failed to create employee.')
        });
    }
  }

  disable(id: string): void {
    this.api.disableEmployee(id).subscribe(() => {
      this.toast.success('Employee disabled.');
      this.load();
    });
  }
}
