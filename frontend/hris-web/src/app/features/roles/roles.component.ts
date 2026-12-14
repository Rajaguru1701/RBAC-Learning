import { Component, inject, OnInit, signal } from '@angular/core';
import { RoleMatrix } from '../../core/models/hris.models';
import { HrisApiService } from '../../core/services/hris-api.service';

@Component({
  selector: 'app-roles',
  standalone: true,
  template: `
    <div class="page-header">
      <div>
        <h1>Roles &amp; Permissions</h1>
        <p class="page-subtitle">Read-only Role → Permission matrix (Part 6.1)</p>
      </div>
    </div>

    <div class="info-banner" style="margin-bottom:16px;">
      <strong>Permissions = actions. Roles = group of permissions.</strong>
      Code checks permissions only; admins assign roles + scopes to users on the Users &amp; Roles page.
    </div>

    @if (matrix(); as m) {
      <div class="card" style="overflow-x:auto;">
        <table>
          <thead>
            <tr>
              <th>Module</th>
              <th>Permission</th>
              @for (r of m.roles; track r.id) {
                <th style="text-align:center;">
                  <div>{{ r.name }}</div>
                  <div style="font-size:10px;font-weight:400;color:var(--muted);">{{ r.scopeLevel }}</div>
                </th>
              }
            </tr>
          </thead>
          <tbody>
            @for (p of m.permissions; track p.id) {
              <tr>
                <td><span class="badge">{{ p.module }}</span></td>
                <td>
                  <code>{{ p.key }}</code>
                  @if (p.description) {
                    <div style="font-size:11px;color:var(--muted);">{{ p.description }}</div>
                  }
                </td>
                @for (r of m.roles; track r.id) {
                  <td style="text-align:center;font-size:15px;">
                    @if (r.permissions.includes(p.key)) {
                      <span style="color:var(--success);font-weight:700;">✔</span>
                    } @else {
                      <span style="color:#cbd5e1;">–</span>
                    }
                  </td>
                }
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else {
      <div class="card">Loading role matrix...</div>
    }
  `
})
export class RolesComponent implements OnInit {
  private api = inject(HrisApiService);
  matrix = signal<RoleMatrix | null>(null);

  ngOnInit(): void {
    this.api.getRoleMatrix().subscribe(data => this.matrix.set(data));
  }
}
