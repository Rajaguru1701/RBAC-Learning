using Hris.Api.Auth;
using Hris.Api.Domain;
using Hris.Api.Models;
using Hris.Api.Repositories;

namespace Hris.Api.Services;

public interface IBranchService
{
    Task<IReadOnlyList<BranchDto>> ListAsync(Guid? companyId = null);
    Task<ServiceResult<BranchDto>> GetAsync(Guid id);
    Task<ServiceResult<BranchDto>> CreateAsync(CreateBranchDto dto);
    Task<ServiceResult<BranchDto>> UpdateAsync(Guid id, UpdateBranchDto dto);
    Task<ServiceResult<bool>> DisableAsync(Guid id);
}

public class BranchService : IBranchService
{
    private readonly IBranchRepository _branches;
    private readonly ICompanyRepository _companies;
    private readonly ICurrentUserAccessor _currentUser;

    public BranchService(
        IBranchRepository branches,
        ICompanyRepository companies,
        ICurrentUserAccessor currentUser)
    {
        _branches = branches;
        _companies = companies;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<BranchDto>> ListAsync(Guid? companyId = null)
    {
        var user = await _currentUser.GetAsync();
        return user is null ? Array.Empty<BranchDto>() : await _branches.GetScopedAsync(user, companyId);
    }

    public async Task<ServiceResult<BranchDto>> GetAsync(Guid id)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<BranchDto>.Forbidden();

        var dto = await _branches.GetByIdAsync(id);
        if (dto is null) return ServiceResult<BranchDto>.NotFound("Branch not found.");
        if (!ScopeChecker.CanAccessBranch(user, dto.CompanyId, dto.Id)) return ServiceResult<BranchDto>.Forbidden();

        return ServiceResult<BranchDto>.Ok(dto);
    }

    public async Task<ServiceResult<BranchDto>> CreateAsync(CreateBranchDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<BranchDto>.Forbidden();

        var companyId = dto.CompanyId ?? user.CompanyIds.FirstOrDefault();
        if (companyId == Guid.Empty)
            return ServiceResult<BranchDto>.BadRequest("CompanyId is required.");

        if (!ScopeChecker.CanAccessCompany(user, companyId))
            return ServiceResult<BranchDto>.Forbidden("You cannot create branches in another company.");

        var company = await _companies.GetByIdAsync(companyId);
        if (company is null) return ServiceResult<BranchDto>.NotFound("Company not found.");

        var name = dto.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return ServiceResult<BranchDto>.BadRequest("Branch name is required.");

        if (await _branches.NameExistsInCompanyAsync(companyId, name))
            return ServiceResult<BranchDto>.Conflict($"Branch '{name}' already exists in this company.");

        var entity = new Branch
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = name,
            City = dto.City?.Trim(),
            IsActive = true
        };

        await _branches.AddAsync(entity);
        return ServiceResult<BranchDto>.Created((await _branches.GetByIdAsync(entity.Id))!);
    }

    public async Task<ServiceResult<BranchDto>> UpdateAsync(Guid id, UpdateBranchDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<BranchDto>.Forbidden();

        var entity = await _branches.FindEntityAsync(id);
        if (entity is null) return ServiceResult<BranchDto>.NotFound("Branch not found.");

        if (!ScopeChecker.CanAccessCompany(user, entity.CompanyId))
            return ServiceResult<BranchDto>.Forbidden("You cannot edit branches outside your company.");

        var name = dto.Name.Trim();
        if (await _branches.NameExistsInCompanyAsync(entity.CompanyId, name, id))
            return ServiceResult<BranchDto>.Conflict($"Branch '{name}' already exists in this company.");

        entity.Name = name;
        entity.City = dto.City?.Trim();
        entity.IsActive = dto.IsActive;

        await _branches.UpdateAsync(entity);
        return ServiceResult<BranchDto>.Ok((await _branches.GetByIdAsync(id))!);
    }

    public async Task<ServiceResult<bool>> DisableAsync(Guid id)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<bool>.Forbidden();

        var entity = await _branches.FindEntityAsync(id);
        if (entity is null) return ServiceResult<bool>.NotFound("Branch not found.");

        if (!ScopeChecker.CanAccessCompany(user, entity.CompanyId))
            return ServiceResult<bool>.Forbidden("You cannot disable branches outside your company.");

        entity.IsActive = false;
        await _branches.UpdateAsync(entity);
        return ServiceResult<bool>.Ok(true);
    }
}
