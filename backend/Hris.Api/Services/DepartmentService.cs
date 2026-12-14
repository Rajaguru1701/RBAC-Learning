using Hris.Api.Auth;
using Hris.Api.Domain;
using Hris.Api.Models;
using Hris.Api.Repositories;

namespace Hris.Api.Services;

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentDto>> ListAsync(Guid? branchId = null);
    Task<ServiceResult<DepartmentDto>> GetAsync(Guid id);
    Task<ServiceResult<DepartmentDto>> CreateAsync(CreateDepartmentDto dto);
    Task<ServiceResult<DepartmentDto>> UpdateAsync(Guid id, UpdateDepartmentDto dto);
    Task<ServiceResult<bool>> DisableAsync(Guid id);
}

public class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departments;
    private readonly IBranchRepository _branches;
    private readonly ICurrentUserAccessor _currentUser;

    public DepartmentService(
        IDepartmentRepository departments,
        IBranchRepository branches,
        ICurrentUserAccessor currentUser)
    {
        _departments = departments;
        _branches = branches;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DepartmentDto>> ListAsync(Guid? branchId = null)
    {
        var user = await _currentUser.GetAsync();
        return user is null ? Array.Empty<DepartmentDto>() : await _departments.GetScopedAsync(user, branchId);
    }

    public async Task<ServiceResult<DepartmentDto>> GetAsync(Guid id)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<DepartmentDto>.Forbidden();

        var dto = await _departments.GetByIdAsync(id);
        if (dto is null) return ServiceResult<DepartmentDto>.NotFound("Department not found.");
        if (!ScopeChecker.CanAccessDepartment(user, dto.CompanyId, dto.BranchId, dto.Id))
            return ServiceResult<DepartmentDto>.Forbidden();

        return ServiceResult<DepartmentDto>.Ok(dto);
    }

    public async Task<ServiceResult<DepartmentDto>> CreateAsync(CreateDepartmentDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<DepartmentDto>.Forbidden();

        var branch = await _branches.GetByIdAsync(dto.BranchId);
        if (branch is null) return ServiceResult<DepartmentDto>.NotFound("Branch not found.");

        if (!ScopeChecker.CanManageAtCompanyOrBranch(user, branch.CompanyId, branch.Id))
            return ServiceResult<DepartmentDto>.Forbidden("You cannot create departments in this branch.");

        var name = dto.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult<DepartmentDto>.BadRequest("Department name is required.");

        if (await _departments.NameExistsInBranchAsync(branch.Id, name))
            return ServiceResult<DepartmentDto>.Conflict($"Department '{name}' already exists in this branch.");

        var entity = new Department
        {
            Id = Guid.NewGuid(),
            BranchId = branch.Id,
            Name = name,
            IsActive = true
        };

        await _departments.AddAsync(entity);
        return ServiceResult<DepartmentDto>.Created((await _departments.GetByIdAsync(entity.Id))!);
    }

    public async Task<ServiceResult<DepartmentDto>> UpdateAsync(Guid id, UpdateDepartmentDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<DepartmentDto>.Forbidden();

        var existing = await _departments.GetByIdAsync(id);
        if (existing is null) return ServiceResult<DepartmentDto>.NotFound("Department not found.");

        if (!ScopeChecker.CanManageAtCompanyOrBranch(user, existing.CompanyId, existing.BranchId))
            return ServiceResult<DepartmentDto>.Forbidden("You cannot edit departments outside your scope.");

        var targetBranch = await _branches.GetByIdAsync(dto.BranchId);
        if (targetBranch is null) return ServiceResult<DepartmentDto>.NotFound("Target branch not found.");

        if (!ScopeChecker.CanManageAtCompanyOrBranch(user, targetBranch.CompanyId, targetBranch.Id))
            return ServiceResult<DepartmentDto>.Forbidden("You cannot move a department into a branch outside your scope.");

        var name = dto.Name.Trim();
        if (await _departments.NameExistsInBranchAsync(targetBranch.Id, name, id))
            return ServiceResult<DepartmentDto>.Conflict($"Department '{name}' already exists in this branch.");

        var entity = await _departments.FindEntityAsync(id);
        if (entity is null) return ServiceResult<DepartmentDto>.NotFound("Department not found.");

        entity.BranchId = targetBranch.Id;
        entity.Name = name;
        entity.IsActive = dto.IsActive;

        await _departments.UpdateAsync(entity);
        return ServiceResult<DepartmentDto>.Ok((await _departments.GetByIdAsync(id))!);
    }

    public async Task<ServiceResult<bool>> DisableAsync(Guid id)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<bool>.Forbidden();

        var existing = await _departments.GetByIdAsync(id);
        if (existing is null) return ServiceResult<bool>.NotFound("Department not found.");

        if (!ScopeChecker.CanManageAtCompanyOrBranch(user, existing.CompanyId, existing.BranchId))
            return ServiceResult<bool>.Forbidden("You cannot disable departments outside your scope.");

        var entity = await _departments.FindEntityAsync(id);
        if (entity is null) return ServiceResult<bool>.NotFound("Department not found.");

        entity.IsActive = false;
        await _departments.UpdateAsync(entity);
        return ServiceResult<bool>.Ok(true);
    }
}
