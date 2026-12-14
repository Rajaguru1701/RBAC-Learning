import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastService } from '../../core/auth/toast.service';
import { HasPermissionDirective } from '../../core/directives/has-permission.directive';
import { Branch, Company } from '../../core/models/hris.models';
import { HrisApiService } from '../../core/services/hris-api.service';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-branches',
  standalone: true,
  imports: [FormsModule, HasPermissionDirective],
  template: `
    <div class="page-header">
      <div>
        <h1>Branches</h1>
        <p class="page-subtitle">Scoped by company / branch</p>
      </div>
      <button *hasPermission="'branch.manage'" type="button" class="btn btn-primary" (click)="openCreate()">
        + Add Branch
      </button>
    </div>

    <div class="card">
      <table>
        <thead>
          <tr>
            <th>Branch Name</th>
            <th>City</th>
            <th>Company</th>
            <th>Status</th>
            <th *hasPermission="'branch.manage'">Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (b of branches(); track b.id) {
            <tr>
              <td><strong>{{ b.name }}</strong></td>
              <td>{{ b.city || '—' }}</td>
              <td>{{ b.companyName }}</td>
              <td>
                <span class="badge" [class.badge-active]="b.isActive" [class.badge-inactive]="!b.isActive">
                  {{ b.isActive ? 'Active' : 'Disabled' }}
                </span>
              </td>
              <td *hasPermission="'branch.manage'">
                <button type="button" class="btn btn-sm" (click)="openEdit(b)">Edit</button>
                @if (b.isActive) {
                  <button type="button" class="btn btn-sm btn-danger" style="margin-left:6px;" (click)="disable(b.id)">
                    Disable
                  </button>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="5" class="page-subtitle">No branches in your scope.</td></tr>
          }
        </tbody>
      </table>
    </div>

    @if (showModal()) {
      <div class="modal-backdrop">
        <div class="modal">
          <h3 style="margin:0 0 14px;">{{ editingId() ? 'Edit Branch' : 'New Branch' }}</h3>
          <form (ngSubmit)="save()" class="form-grid">
            @if (!editingId() && companies().length > 1) {
              <div class="form-field">
                <label>Company</label>
                <select [(ngModel)]="form.companyId" name="companyId" required>
                  @for (c of companies(); track c.id) {
                    <option [value]="c.id">{{ c.name }}</option>
                  }
                </select>
              </div>
            }
            <div class="form-field">
              <label>Branch Name</label>
              <input [(ngModel)]="form.name" name="name" required />
            </div>
            <div class="form-field">
              <label>City</label>
              <input [(ngModel)]="form.city" name="city" />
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
export class BranchesComponent implements OnInit {
  private api = inject(HrisApiService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);

  branches = signal<Branch[]>([]);
  companies = signal<Company[]>([]);
  showModal = signal(false);
  editingId = signal<string | null>(null);
  form = { companyId: '', name: '', city: '', isActive: true };

  ngOnInit(): void {
    this.load();
    if (this.auth.has('company.view')) {
      this.api.getCompanies().subscribe(c => this.companies.set(c));
    }
  }

  load(): void {
    this.api.getBranches().subscribe(data => this.branches.set(data));
  }

  openCreate(): void {
    this.editingId.set(null);
    this.form = {
      companyId: this.companies()[0]?.id ?? '',
      name: '',
      city: '',
      isActive: true
    };
    this.showModal.set(true);
  }

  openEdit(b: Branch): void {
    this.editingId.set(b.id);
    this.form = { companyId: b.companyId, name: b.name, city: b.city ?? '', isActive: b.isActive };
    this.showModal.set(true);
  }

  save(): void {
    const id = this.editingId();
    if (id) {
      this.api.updateBranch(id, { name: this.form.name, city: this.form.city || null, isActive: this.form.isActive }).subscribe({
        next: () => {
          this.toast.success('Branch updated.');
          this.showModal.set(false);
          this.load();
        },
        error: err => this.toast.error(err.error?.message || 'Failed to update branch.')
      });
    } else {
      this.api.createBranch({ companyId: this.form.companyId || null, name: this.form.name, city: this.form.city || null }).subscribe({
        next: () => {
          this.toast.success('Branch created.');
          this.showModal.set(false);
          this.load();
        },
        error: err => this.toast.error(err.error?.message || 'Failed to create branch.')
      });
    }
  }

  disable(id: string): void {
    this.api.disableBranch(id).subscribe(() => {
      this.toast.success('Branch disabled.');
      this.load();
    });
  }
}
