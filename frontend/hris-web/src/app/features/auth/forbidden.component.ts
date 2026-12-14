import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-forbidden',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="card" style="max-width:480px;margin:40px auto;text-align:center;">
      <div style="font-size:36px;margin-bottom:8px;">403</div>
      <h2 style="margin:0 0 8px;">Access Forbidden</h2>
      <p class="page-subtitle" style="margin-bottom:16px;">
        Your current role permissions do not allow opening this screen.
      </p>
      <a routerLink="/" class="btn btn-primary" style="text-decoration:none;">Back to Dashboard</a>
    </div>
  `
})
export class ForbiddenComponent {}
