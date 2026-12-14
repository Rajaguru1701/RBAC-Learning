import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/auth/auth.service';
import { ToastService } from '../../core/auth/toast.service';
import { HasPermissionDirective } from '../../core/directives/has-permission.directive';
import { Branch, Department } from '../../core/models/hris.models';
import { HrisApiService } from '../../core/services/hris-api.service';

@Component({
  selector: 'app-departments',
  standalone: true,
  imports: [FormsModule, HasPermissionDirective],
  template: `
    <div class="page-header">
      <div>
        <h1>Departments</h1>
        <p class="page-subtitle">Scoped by company / branch / department</p>
      </div>
      <button *hasPermission="'department.manage'" type="button" class="btn btn-primary" (click)="openCreate()">
        + Add Department
      </button>
    </div>

    <div class="card">
      <table>
        <thead>
          <tr>
            <th>Department</th>
            <th>Branch</th>
            <th>Company</th>
            <th>Status</th>
            <th *hasPermission="'department.manage'">Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (d of departments(); track d.id) {
            <tr>
              <td><strong>{{ d.name }}</strong></td>
              <td>{{ d.branchName }}</td>
              <td>{{ d.companyName }}</td>
              <td>
                <span class="badge" [class.badge-active]="d.isActive" [class.badge-inactive]="!d.isActive">
                  {{ d.isActive ? 'Active' : 'Disabled' }}
                </span>
              </td>
              <td *hasPermission="'department.manage'">
                <button type="button" class="btn btn-sm" (click)="openEdit(d)">Edit</button>
                @if (d.isActive) {
                  <button type="button" class="btn btn-sm btn-danger" style="margin-left:6px;" (click)="disable(d.id)">
                    Disable
                  </button>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="5" class="page-subtitle">No departments in your scope.</td></tr>
          }
        </tbody>
      </table>
    </div>

    @if (showModal()) {
      <div class="modal-backdrop">
        <div class="modal">
          <h3 style="margin:0 0 14px;">{{ editingId() ? 'Edit Department' : 'New Department' }}</h3>
          <form (ngSubmit)="save()" class="form-grid">
            <div class="form-field">
              <label>Branch</label>
              <select [(ngModel)]="form.branchId" name="branchId" required>
                @for (b of branches(); track b.id) {
                  <option [value]="b.id">{{ b.name }} ({{ b.companyName }})</option>
                }
              </select>
            </div>
            <div class="form-field">
              <label>Department Name</label>
              <input [(ngModel)]="form.name" name="name" required />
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
export class DepartmentsComponent implements OnInit {
  private api = inject(HrisApiService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);

  departments = signal<Department[]>([]);
  branches = signal<Branch[]>([]);
  showModal = signal(false);
  editingId = signal<string | null>(null);
  form = { branchId: '', name: '', isActive: true };

  ngOnInit(): void {
    this.load();
    if (this.auth.has('branch.view')) {
      this.api.getBranches().subscribe(b => this.branches.set(b));
    }
  }

  load(): void {
    this.api.getDepartments().subscribe(data => this.departments.set(data));
  }

  openCreate(): void {
    this.editingId.set(null);
    this.form = { branchId: this.branches()[0]?.id ?? '', name: '', isActive: true };
    this.showModal.set(true);
  }

  openEdit(d: Department): void {
    this.editingId.set(d.id);
    this.form = { branchId: d.branchId, name: d.name, isActive: d.isActive };
    this.showModal.set(true);
  }

  save(): void {
    const id = this.editingId();
    if (id) {
      this.api.updateDepartment(id, { branchId: this.form.branchId, name: this.form.name, isActive: this.form.isActive }).subscribe({
        next: () => {
          this.toast.success('Department updated.');
          this.showModal.set(false);
          this.load();
        },
        error: err => this.toast.error(err.error?.message || 'Failed to update department.')
      });
    } else {
      this.api.createDepartment({ branchId: this.form.branchId, name: this.form.name }).subscribe({
        next: () => {
          this.toast.success('Department created.');
          this.showModal.set(false);
          this.load();
        },
        error: err => this.toast.error(err.error?.message || 'Failed to create department.')
      });
    }
  }

  disable(id: string): void {
    this.api.disableDepartment(id).subscribe(() => {
      this.toast.success('Department disabled.');
      this.load();
    });
  }
}
