import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AuditLogDto,
  Branch,
  Company,
  Department,
  Employee,
  RoleDto,
  RoleMatrix,
  UserDto
} from '../models/hris.models';

@Injectable({ providedIn: 'root' })
export class HrisApiService {
  private http = inject(HttpClient);

  // Companies
  getCompanies(): Observable<Company[]> {
    return this.http.get<Company[]>('/api/companies');
  }
  createCompany(payload: {
    name: string;
    code: string;
    adminEmail?: string | null;
    adminFullName?: string | null;
    adminPassword?: string | null;
  }): Observable<Company> {
    return this.http.post<Company>('/api/companies', payload);
  }
  updateCompany(id: string, payload: { name: string; code: string; isActive: boolean }): Observable<Company> {
    return this.http.put<Company>(`/api/companies/${id}`, payload);
  }
  disableCompany(id: string): Observable<boolean> {
    return this.http.delete<boolean>(`/api/companies/${id}`);
  }

  // Branches
  getBranches(companyId?: string): Observable<Branch[]> {
    const query = companyId ? `?companyId=${companyId}` : '';
    return this.http.get<Branch[]>(`/api/branches${query}`);
  }
  createBranch(payload: { companyId?: string | null; name: string; city?: string | null }): Observable<Branch> {
    return this.http.post<Branch>('/api/branches', payload);
  }
  updateBranch(id: string, payload: { name: string; city?: string | null; isActive: boolean }): Observable<Branch> {
    return this.http.put<Branch>(`/api/branches/${id}`, payload);
  }
  disableBranch(id: string): Observable<boolean> {
    return this.http.delete<boolean>(`/api/branches/${id}`);
  }

  // Departments
  getDepartments(branchId?: string): Observable<Department[]> {
    const query = branchId ? `?branchId=${branchId}` : '';
    return this.http.get<Department[]>(`/api/departments${query}`);
  }
  createDepartment(payload: { branchId: string; name: string }): Observable<Department> {
    return this.http.post<Department>('/api/departments', payload);
  }
  updateDepartment(id: string, payload: { branchId: string; name: string; isActive: boolean }): Observable<Department> {
    return this.http.put<Department>(`/api/departments/${id}`, payload);
  }
  disableDepartment(id: string): Observable<boolean> {
    return this.http.delete<boolean>(`/api/departments/${id}`);
  }

  // Employees
  getEmployees(): Observable<Employee[]> {
    return this.http.get<Employee[]>('/api/employees');
  }
  getMyProfile(): Observable<Employee> {
    return this.http.get<Employee>('/api/employees/me');
  }
  updateMyProfile(payload: { fullName: string }): Observable<Employee> {
    return this.http.put<Employee>('/api/employees/me', payload);
  }
  createEmployee(payload: {
    departmentId: string;
    employeeCode: string;
    fullName: string;
    email: string;
    designation?: string | null;
    joinDate?: string | null;
  }): Observable<Employee> {
    return this.http.post<Employee>('/api/employees', payload);
  }
  updateEmployee(
    id: string,
    payload: {
      departmentId: string;
      employeeCode: string;
      fullName: string;
      email: string;
      designation?: string | null;
      joinDate?: string | null;
      isActive: boolean;
    }
  ): Observable<Employee> {
    return this.http.put<Employee>(`/api/employees/${id}`, payload);
  }
  disableEmployee(id: string): Observable<boolean> {
    return this.http.delete<boolean>(`/api/employees/${id}`);
  }

  // Roles & Users & Audit
  getRoleMatrix(): Observable<RoleMatrix> {
    return this.http.get<RoleMatrix>('/api/roles');
  }
  getAssignableRoles(): Observable<RoleDto[]> {
    return this.http.get<RoleDto[]>('/api/roles/assignable');
  }
  getUsers(): Observable<UserDto[]> {
    return this.http.get<UserDto[]>('/api/users');
  }
  createUser(payload: {
    email: string;
    fullName: string;
    password: string;
    employeeId?: string | null;
  }): Observable<UserDto> {
    return this.http.post<UserDto>('/api/users', payload);
  }
  assignRole(
    userId: string,
    payload: {
      roleId: number;
      companyId?: string | null;
      branchId?: string | null;
      departmentId?: string | null;
    }
  ): Observable<UserDto> {
    return this.http.post<UserDto>(`/api/users/${userId}/roles`, payload);
  }
  removeRole(userId: string, userRoleId: string): Observable<UserDto> {
    return this.http.delete<UserDto>(`/api/users/${userId}/roles/${userRoleId}`);
  }
  getAuditLogs(): Observable<AuditLogDto[]> {
    return this.http.get<AuditLogDto[]>('/api/audit-logs');
  }
}
