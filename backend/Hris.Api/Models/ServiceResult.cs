using Hris.Api.Auth;

namespace Hris.Api.Models;

public enum ServiceStatus
{
    Ok,
    Created,
    NotFound,
    Forbidden,
    BadRequest,
    Conflict
}

public class ServiceResult<T>
{
    public ServiceStatus Status { get; }
    public T? Data { get; }
    public string? Error { get; }

    private ServiceResult(ServiceStatus status, T? data, string? error)
    {
        Status = status;
        Data = data;
        Error = error;
    }

    public static ServiceResult<T> Ok(T data) => new(ServiceStatus.Ok, data, null);
    public static ServiceResult<T> Created(T data) => new(ServiceStatus.Created, data, null);
    public static ServiceResult<T> NotFound(string message = "Resource not found.") => new(ServiceStatus.NotFound, default, message);
    public static ServiceResult<T> Forbidden(string message = "You do not have scope access to this resource.") => new(ServiceStatus.Forbidden, default, message);
    public static ServiceResult<T> BadRequest(string message) => new(ServiceStatus.BadRequest, default, message);
    public static ServiceResult<T> Conflict(string message) => new(ServiceStatus.Conflict, default, message);
}

public static class ScopeChecker
{
    public static bool CanAccessCompany(CurrentUser user, Guid companyId) =>
        user.IsGlobal || user.CompanyIds.Contains(companyId);

    public static bool CanAccessBranch(CurrentUser user, Guid companyId, Guid branchId) =>
        user.IsGlobal || user.CompanyIds.Contains(companyId) || user.BranchIds.Contains(branchId);

    public static bool CanAccessDepartment(CurrentUser user, Guid companyId, Guid branchId, Guid departmentId) =>
        user.IsGlobal ||
        user.CompanyIds.Contains(companyId) ||
        user.BranchIds.Contains(branchId) ||
        user.DepartmentIds.Contains(departmentId);

    public static bool CanAccessEmployee(CurrentUser user, Guid companyId, Guid branchId, Guid departmentId, Guid employeeId) =>
        CanAccessDepartment(user, companyId, branchId, departmentId) ||
        user.EmployeeId == employeeId;

    public static bool CanManageAtCompanyOrBranch(CurrentUser user, Guid companyId, Guid branchId) =>
        user.IsGlobal || user.CompanyIds.Contains(companyId) || user.BranchIds.Contains(branchId);
}
