export interface MeRole {
  userRoleId: string;
  role: string;
  scopeLevel: string;
  companyId: string | null;
  companyName: string | null;
  branchId: string | null;
  branchName: string | null;
  departmentId: string | null;
  departmentName: string | null;
}

export interface Me {
  userId: string;
  employeeId: string | null;
  email: string;
  fullName: string;
  roles: MeRole[];
  permissions: string[];
}

export interface Company {
  id: string;
  name: string;
  code: string;
  isActive: boolean;
  createdAt: string;
}

export interface Branch {
  id: string;
  companyId: string;
  companyName: string;
  name: string;
  city: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface Department {
  id: string;
  branchId: string;
  branchName: string;
  companyId: string;
  companyName: string;
  name: string;
  isActive: boolean;
  createdAt: string;
}

export interface Employee {
  id: string;
  companyId: string;
  companyName: string;
  branchId: string;
  branchName: string;
  departmentId: string;
  departmentName: string;
  employeeCode: string;
  fullName: string;
  email: string;
  designation: string | null;
  joinDate: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface RolePermissionItem {
  id: number;
  key: string;
  module: string;
  description: string | null;
}

export interface RoleDto {
  id: number;
  name: string;
  scopeLevel: string;
  description: string | null;
  permissions: string[];
}

export interface RoleMatrix {
  roles: RoleDto[];
  permissions: RolePermissionItem[];
}

export interface UserRoleDto {
  id: string;
  roleId: number;
  roleName: string;
  scopeLevel: string;
  companyId: string | null;
  companyName: string | null;
  branchId: string | null;
  branchName: string | null;
  departmentId: string | null;
  departmentName: string | null;
  assignedAt: string;
}

export interface UserDto {
  id: string;
  employeeId: string | null;
  email: string;
  fullName: string;
  isActive: boolean;
  createdAt: string;
  roles: UserRoleDto[];
}

export interface AuditLogDto {
  id: string;
  actorUserId: string;
  actorEmail: string;
  targetUserId: string;
  targetEmail: string;
  action: string;
  roleName: string;
  companyId: string | null;
  companyName: string | null;
  branchId: string | null;
  branchName: string | null;
  departmentId: string | null;
  departmentName: string | null;
  details: string | null;
  createdAt: string;
}
