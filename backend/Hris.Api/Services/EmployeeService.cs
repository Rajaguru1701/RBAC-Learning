using Hris.Api.Auth;
using Hris.Api.Domain;
using Hris.Api.Models;
using Hris.Api.Repositories;

namespace Hris.Api.Services;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeDto>> ListAsync();
    Task<ServiceResult<EmployeeDto>> GetAsync(Guid id);
    Task<ServiceResult<EmployeeDto>> GetMineAsync();
    Task<ServiceResult<EmployeeDto>> UpdateMineAsync(UpdateOwnEmployeeDto dto);
    Task<ServiceResult<EmployeeDto>> CreateAsync(CreateEmployeeDto dto);
    Task<ServiceResult<EmployeeDto>> UpdateAsync(Guid id, UpdateEmployeeDto dto);
    Task<ServiceResult<bool>> DisableAsync(Guid id);
}

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employees;
    private readonly IDepartmentRepository _departments;
    private readonly ICurrentUserAccessor _currentUser;

    public EmployeeService(
        IEmployeeRepository employees,
        IDepartmentRepository departments,
        ICurrentUserAccessor currentUser)
    {
        _employees = employees;
        _departments = departments;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<EmployeeDto>> ListAsync()
    {
        var user = await _currentUser.GetAsync();
        return user is null ? Array.Empty<EmployeeDto>() : await _employees.GetScopedAsync(user);
    }

    public async Task<ServiceResult<EmployeeDto>> GetAsync(Guid id)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<EmployeeDto>.Forbidden();

        var dto = await _employees.GetByIdAsync(id);
        if (dto is null) return ServiceResult<EmployeeDto>.NotFound("Employee not found.");

        if (!ScopeChecker.CanAccessEmployee(user, dto.CompanyId, dto.BranchId, dto.DepartmentId, dto.Id))
            return ServiceResult<EmployeeDto>.Forbidden();

        return ServiceResult<EmployeeDto>.Ok(dto);
    }

    public async Task<ServiceResult<EmployeeDto>> GetMineAsync()
    {
        var user = await _currentUser.GetAsync();
        if (user?.EmployeeId is null)
            return ServiceResult<EmployeeDto>.NotFound("No employee profile is linked to this account.");

        var dto = await _employees.GetByIdAsync(user.EmployeeId.Value);
        return dto is null
            ? ServiceResult<EmployeeDto>.NotFound("Employee profile not found.")
            : ServiceResult<EmployeeDto>.Ok(dto);
    }

    public async Task<ServiceResult<EmployeeDto>> UpdateMineAsync(UpdateOwnEmployeeDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user?.EmployeeId is null)
            return ServiceResult<EmployeeDto>.NotFound("No employee profile is linked to this account.");

        var entity = await _employees.FindEntityAsync(user.EmployeeId.Value);
        if (entity is null) return ServiceResult<EmployeeDto>.NotFound("Employee profile not found.");

        var fullName = dto.FullName.Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            return ServiceResult<EmployeeDto>.BadRequest("Full name is required.");

        entity.FullName = fullName;
        await _employees.UpdateAsync(entity);

        return ServiceResult<EmployeeDto>.Ok((await _employees.GetByIdAsync(entity.Id))!);
    }

    public async Task<ServiceResult<EmployeeDto>> CreateAsync(CreateEmployeeDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<EmployeeDto>.Forbidden();

        var dept = await _departments.GetByIdAsync(dto.DepartmentId);
        if (dept is null) return ServiceResult<EmployeeDto>.NotFound("Department not found.");

        if (!ScopeChecker.CanManageAtCompanyOrBranch(user, dept.CompanyId, dept.BranchId))
            return ServiceResult<EmployeeDto>.Forbidden("You cannot add employees outside your scope.");

        var code = dto.EmployeeCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email))
            return ServiceResult<EmployeeDto>.BadRequest("Employee code, full name, and email are required.");

        if (await _employees.CodeExistsInCompanyAsync(dept.CompanyId, code))
            return ServiceResult<EmployeeDto>.Conflict($"Employee code '{code}' already exists in this company.");

        var entity = new Employee
        {
            Id = Guid.NewGuid(),
            CompanyId = dept.CompanyId,
            BranchId = dept.BranchId,
            DepartmentId = dept.Id,
            EmployeeCode = code,
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim(),
            Designation = dto.Designation?.Trim(),
            JoinDate = dto.JoinDate,
            IsActive = true
        };

        await _employees.AddAsync(entity);
        return ServiceResult<EmployeeDto>.Created((await _employees.GetByIdAsync(entity.Id))!);
    }

    public async Task<ServiceResult<EmployeeDto>> UpdateAsync(Guid id, UpdateEmployeeDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<EmployeeDto>.Forbidden();

        var entity = await _employees.FindEntityAsync(id);
        if (entity is null) return ServiceResult<EmployeeDto>.NotFound("Employee not found.");

        if (!ScopeChecker.CanManageAtCompanyOrBranch(user, entity.CompanyId, entity.BranchId))
            return ServiceResult<EmployeeDto>.Forbidden("You cannot edit employees outside your scope.");

        var dept = await _departments.GetByIdAsync(dto.DepartmentId);
        if (dept is null) return ServiceResult<EmployeeDto>.NotFound("Department not found.");

        if (!ScopeChecker.CanManageAtCompanyOrBranch(user, dept.CompanyId, dept.BranchId))
            return ServiceResult<EmployeeDto>.Forbidden("You cannot transfer an employee outside your scope.");

        var code = dto.EmployeeCode.Trim().ToUpperInvariant();
        if (await _employees.CodeExistsInCompanyAsync(dept.CompanyId, code, id))
            return ServiceResult<EmployeeDto>.Conflict($"Employee code '{code}' already exists in this company.");

        entity.CompanyId = dept.CompanyId;
        entity.BranchId = dept.BranchId;
        entity.DepartmentId = dept.Id;
        entity.EmployeeCode = code;
        entity.FullName = dto.FullName.Trim();
        entity.Email = dto.Email.Trim();
        entity.Designation = dto.Designation?.Trim();
        entity.JoinDate = dto.JoinDate;
        entity.IsActive = dto.IsActive;

        await _employees.UpdateAsync(entity);
        return ServiceResult<EmployeeDto>.Ok((await _employees.GetByIdAsync(id))!);
    }

    public async Task<ServiceResult<bool>> DisableAsync(Guid id)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<bool>.Forbidden();

        var entity = await _employees.FindEntityAsync(id);
        if (entity is null) return ServiceResult<bool>.NotFound("Employee not found.");

        if (!ScopeChecker.CanManageAtCompanyOrBranch(user, entity.CompanyId, entity.BranchId))
            return ServiceResult<bool>.Forbidden("You cannot disable employees outside your scope.");

        entity.IsActive = false;
        await _employees.UpdateAsync(entity);
        return ServiceResult<bool>.Ok(true);
    }
}
