namespace Hris.Api.Models;

public record LoginRequest(string Email, string Password);

public record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);

public record MeRoleDto(
    Guid UserRoleId,
    string Role,
    string ScopeLevel,
    Guid? CompanyId,
    string? CompanyName,
    Guid? BranchId,
    string? BranchName,
    Guid? DepartmentId,
    string? DepartmentName);

public record MeResponse(
    Guid UserId,
    Guid? EmployeeId,
    string Email,
    string FullName,
    IReadOnlyList<MeRoleDto> Roles,
    IReadOnlyList<string> Permissions);
