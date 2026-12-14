import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastService } from '../../core/auth/toast.service';
import { HasPermissionDirective } from '../../core/directives/has-permission.directive';
import { Company } from '../../core/models/hris.models';
import { HrisApiService } from '../../core/services/hris-api.service';

@Component({
  selector: 'app-companies',
  standalone: true,
  imports: [FormsModule, HasPermissionDirective],
  template: `
    <div class="page-header">
      <div>
        <h1>Companies</h1>
        <p class="page-subtitle">Scoped by company.view / company.manage</p>
      </div>
      <button *hasPermission="'company.manage'" type="button" class="btn btn-primary" (click)="openCreate()">
        + Add Company
      </button>
    </div>

    <div class="card">
      <table>
        <thead>
          <tr>
            <th>Name</th>
            <th>Code</th>
            <th>Status</th>
            <th *hasPermission="'company.manage'">Actions</th>
          </tr>
        </thead>
        <tbody>
          @for (c of companies(); track c.id) {
            <tr>
              <td><strong>{{ c.name }}</strong></td>
              <td><code>{{ c.code }}</code></td>
              <td>
                <span class="badge" [class.badge-active]="c.isActive" [class.badge-inactive]="!c.isActive">
                  {{ c.isActive ? 'Active' : 'Disabled' }}
                </span>
              </td>
              <td *hasPermission="'company.manage'">
                <button type="button" class="btn btn-sm" (click)="openEdit(c)">Edit</button>
                @if (c.isActive) {
                  <button type="button" class="btn btn-sm btn-danger" style="margin-left:6px;" (click)="disable(c.id)">
                    Disable
                  </button>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="4" class="page-subtitle">No companies in your scope.</td></tr>
          }
        </tbody>
      </table>
    </div>

    @if (showModal()) {
      <div class="modal-backdrop">
        <div class="modal">
          <h3 style="margin:0 0 14px;">{{ editingId() ? 'Edit Company' : 'New Company' }}</h3>
          <form (ngSubmit)="save()" class="form-grid">
            <div class="form-field">
              <label>Company Name</label>
              <input [(ngModel)]="form.name" name="name" required />
            </div>
            <div class="form-field">
              <label>Company Code</label>
              <input [(ngModel)]="form.code" name="code" required />
            </div>
            @if (!editingId()) {
              <div class="info-banner">
                Optional: create the first <strong>COMPANY_ADMIN</strong> user right away.
              </div>
              <div class="form-field">
                <label>First Company Admin Email (optional)</label>
                <input type="email" [(ngModel)]="form.adminEmail" name="adminEmail" placeholder="ceo@newco.com" />
              </div>
              <div class="form-field">
                <label>Admin Full Name</label>
                <input [(ngModel)]="form.adminFullName" name="adminFullName" placeholder="Admin Name" />
              </div>
              <div class="form-field">
                <label>Admin Password</label>
                <input type="password" [(ngModel)]="form.adminPassword" name="adminPassword" />
              </div>
            } @else {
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
export class CompaniesComponent implements OnInit {
  private api = inject(HrisApiService);
  private toast = inject(ToastService);

  companies = signal<Company[]>([]);
  showModal = signal(false);
  editingId = signal<string | null>(null);
  form = { name: '', code: '', isActive: true, adminEmail: '', adminFullName: '', adminPassword: '' };

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.getCompanies().subscribe(data => this.companies.set(data));
  }

  openCreate(): void {
    this.editingId.set(null);
    this.form = { name: '', code: '', isActive: true, adminEmail: '', adminFullName: '', adminPassword: '' };
    this.showModal.set(true);
  }

  openEdit(c: Company): void {
    this.editingId.set(c.id);
    this.form = { name: c.name, code: c.code, isActive: c.isActive, adminEmail: '', adminFullName: '', adminPassword: '' };
    this.showModal.set(true);
  }

  save(): void {
    const id = this.editingId();
    if (id) {
      this.api.updateCompany(id, { name: this.form.name, code: this.form.code, isActive: this.form.isActive }).subscribe({
        next: () => {
          this.toast.success('Company updated.');
          this.showModal.set(false);
          this.load();
        },
        error: err => this.toast.error(err.error?.message || 'Failed to update company.')
      });
    } else {
      this.api
        .createCompany({
          name: this.form.name,
          code: this.form.code,
          adminEmail: this.form.adminEmail || null,
          adminFullName: this.form.adminFullName || null,
          adminPassword: this.form.adminPassword || null
        })
        .subscribe({
          next: () => {
            this.toast.success('Company created.');
            this.showModal.set(false);
            this.load();
          },
          error: err => this.toast.error(err.error?.message || 'Failed to create company.')
        });
    }
  }

  disable(id: string): void {
    this.api.disableCompany(id).subscribe(() => {
      this.toast.success('Company disabled.');
      this.load();
    });
  }
}
