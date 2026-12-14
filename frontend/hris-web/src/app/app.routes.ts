import { Routes } from '@angular/router';
import { authGuard, permissionGuard } from './core/guards/permission.guard';
import { ShellComponent } from './layout/shell.component';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent)
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      {
        path: '',
        loadComponent: () => import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent)
      },
      {
        path: 'me',
        canActivate: [permissionGuard('employee.view-own')],
        loadComponent: () => import('./features/employees/my-profile.component').then(m => m.MyProfileComponent)
      },
      {
        path: 'companies',
        canActivate: [permissionGuard('company.view')],
        loadComponent: () => import('./features/companies/companies.component').then(m => m.CompaniesComponent)
      },
      {
        path: 'branches',
        canActivate: [permissionGuard('branch.view')],
        loadComponent: () => import('./features/branches/branches.component').then(m => m.BranchesComponent)
      },
      {
        path: 'departments',
        canActivate: [permissionGuard('department.view')],
        loadComponent: () => import('./features/departments/departments.component').then(m => m.DepartmentsComponent)
      },
      {
        path: 'employees',
        canActivate: [permissionGuard('employee.view')],
        loadComponent: () => import('./features/employees/employees.component').then(m => m.EmployeesComponent)
      },
      {
        path: 'users',
        canActivate: [permissionGuard('user.view')],
        loadComponent: () => import('./features/users/users.component').then(m => m.UsersComponent)
      },
      {
        path: 'roles',
        canActivate: [permissionGuard('user.view')],
        loadComponent: () => import('./features/roles/roles.component').then(m => m.RolesComponent)
      },
      {
        path: 'audit',
        canActivate: [permissionGuard('audit.view')],
        loadComponent: () => import('./features/audit/audit-logs.component').then(m => m.AuditLogsComponent)
      },
      {
        path: 'forbidden',
        loadComponent: () => import('./features/auth/forbidden.component').then(m => m.ForbiddenComponent)
      }
    ]
  },
  { path: '**', redirectTo: '' }
];
