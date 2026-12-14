namespace Hris.Api.Models;

public record CompanyDto(
    Guid Id,
    string Name,
    string Code,
    bool IsActive,
    DateTimeOffset CreatedAt);

public record CreateCompanyDto(
    string Name,
    string Code,
    string? AdminEmail,
    string? AdminFullName,
    string? AdminPassword);

public record UpdateCompanyDto(string Name, string Code, bool IsActive);

public record BranchDto(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    string Name,
    string? City,
    bool IsActive,
    DateTimeOffset CreatedAt);

public record CreateBranchDto(Guid? CompanyId, string Name, string? City);

public record UpdateBranchDto(string Name, string? City, bool IsActive);

public record DepartmentDto(
    Guid Id,
    Guid BranchId,
    string BranchName,
    Guid CompanyId,
    string CompanyName,
    string Name,
    bool IsActive,
    DateTimeOffset CreatedAt);

public record CreateDepartmentDto(Guid BranchId, string Name);

public record UpdateDepartmentDto(Guid BranchId, string Name, bool IsActive);

public record EmployeeDto(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    Guid BranchId,
    string BranchName,
    Guid DepartmentId,
    string DepartmentName,
    string EmployeeCode,
    string FullName,
    string Email,
    string? Designation,
    DateOnly? JoinDate,
    bool IsActive,
    DateTimeOffset CreatedAt);

public record CreateEmployeeDto(
    Guid DepartmentId,
    string EmployeeCode,
    string FullName,
    string Email,
    string? Designation,
    DateOnly? JoinDate);

public record UpdateEmployeeDto(
    Guid DepartmentId,
    string EmployeeCode,
    string FullName,
    string Email,
    string? Designation,
    DateOnly? JoinDate,
    bool IsActive);

public record UpdateOwnEmployeeDto(string FullName);
