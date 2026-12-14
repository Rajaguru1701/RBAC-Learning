import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastService } from '../../core/auth/toast.service';
import { HasPermissionDirective } from '../../core/directives/has-permission.directive';
import { Employee } from '../../core/models/hris.models';
import { HrisApiService } from '../../core/services/hris-api.service';

@Component({
  selector: 'app-my-profile',
  standalone: true,
  imports: [FormsModule, HasPermissionDirective],
  template: `
    <div class="page-header">
      <div>
        <h1>My Profile</h1>
        <p class="page-subtitle">Self-scope view via GET /api/employees/me</p>
      </div>
    </div>

    @if (profile(); as p) {
      <div class="card" style="max-width:560px;">
        <div class="form-grid">
          <div><strong>Employee Code:</strong> <code>{{ p.employeeCode }}</code></div>
          <div><strong>Email:</strong> {{ p.email }}</div>
          <div><strong>Company:</strong> {{ p.companyName }}</div>
          <div><strong>Branch:</strong> {{ p.branchName }}</div>
          <div><strong>Department:</strong> {{ p.departmentName }}</div>
          <div><strong>Designation:</strong> {{ p.designation || '—' }}</div>
        </div>

        <form *hasPermission="'employee.update-own'" (ngSubmit)="save()" class="form-grid" style="margin-top:16px;padding-top:16px;border-top:1px solid var(--border);">
          <div class="form-field">
            <label>Full Name (Self-Editable)</label>
            <input [(ngModel)]="fullName" name="fullName" required />
          </div>
          <div>
            <button type="submit" class="btn btn-primary">Update My Name</button>
          </div>
        </form>
      </div>
    } @else {
      <div class="card">Loading profile...</div>
    }
  `
})
export class MyProfileComponent implements OnInit {
  private api = inject(HrisApiService);
  private toast = inject(ToastService);

  profile = signal<Employee | null>(null);
  fullName = '';

  ngOnInit(): void {
    this.api.getMyProfile().subscribe(p => {
      this.profile.set(p);
      this.fullName = p.fullName;
    });
  }

  save(): void {
    this.api.updateMyProfile({ fullName: this.fullName }).subscribe(p => {
      this.profile.set(p);
      this.toast.success('Profile updated.');
    });
  }
}
