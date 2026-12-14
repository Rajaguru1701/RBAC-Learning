namespace Hris.Api.Models;

public record RolePermissionItemDto(short Id, string Key, string Module, string? Description);

public record RoleDto(
    short Id,
    string Name,
    string ScopeLevel,
    string? Description,
    IReadOnlyList<string> Permissions);

public record RoleMatrixDto(
    IReadOnlyList<RoleDto> Roles,
    IReadOnlyList<RolePermissionItemDto> Permissions);

public record UserRoleDto(
    Guid Id,
    short RoleId,
    string RoleName,
    string ScopeLevel,
    Guid? CompanyId,
    string? CompanyName,
    Guid? BranchId,
    string? BranchName,
    Guid? DepartmentId,
    string? DepartmentName,
    DateTimeOffset AssignedAt);

public record UserDto(
    Guid Id,
    Guid? EmployeeId,
    string Email,
    string FullName,
    bool IsActive,
    DateTimeOffset CreatedAt,
    IReadOnlyList<UserRoleDto> Roles);

public record CreateUserDto(
    string Email,
    string FullName,
    string Password,
    Guid? EmployeeId);

public record AssignRoleDto(
    short RoleId,
    Guid? CompanyId,
    Guid? BranchId,
    Guid? DepartmentId);

public record AuditLogDto(
    Guid Id,
    Guid ActorUserId,
    string ActorEmail,
    Guid TargetUserId,
    string TargetEmail,
    string Action,
    string RoleName,
    Guid? CompanyId,
    string? CompanyName,
    Guid? BranchId,
    string? BranchName,
    Guid? DepartmentId,
    string? DepartmentName,
    string? Details,
    DateTimeOffset CreatedAt);
