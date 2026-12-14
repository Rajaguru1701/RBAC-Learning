using Hris.Api.Auth;
using Hris.Api.Domain;
using Hris.Api.Models;
using Hris.Api.Repositories;
using Microsoft.AspNetCore.Identity;

namespace Hris.Api.Services;

public interface ICompanyService
{
    Task<IReadOnlyList<CompanyDto>> ListAsync();
    Task<ServiceResult<CompanyDto>> GetAsync(Guid id);
    Task<ServiceResult<CompanyDto>> CreateAsync(CreateCompanyDto dto);
    Task<ServiceResult<CompanyDto>> UpdateAsync(Guid id, UpdateCompanyDto dto);
    Task<ServiceResult<bool>> DisableAsync(Guid id);
}

public class CompanyService : ICompanyService
{
    private readonly ICompanyRepository _companies;
    private readonly IUserRoleRepository _userRoles;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IPasswordHasher<User> _passwordHasher;

    public CompanyService(
        ICompanyRepository companies,
        IUserRoleRepository userRoles,
        ICurrentUserAccessor currentUser,
        IPasswordHasher<User> passwordHasher)
    {
        _companies = companies;
        _userRoles = userRoles;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
    }

    public async Task<IReadOnlyList<CompanyDto>> ListAsync()
    {
        var user = await _currentUser.GetAsync();
        return user is null ? Array.Empty<CompanyDto>() : await _companies.GetScopedAsync(user);
    }

    public async Task<ServiceResult<CompanyDto>> GetAsync(Guid id)
    {
        var user = await _currentUser.GetAsync();
        if (user is null) return ServiceResult<CompanyDto>.Forbidden();

        var existing = await _companies.GetByIdAsync(id);
        if (existing is null) return ServiceResult<CompanyDto>.NotFound("Company not found.");
        if (!ScopeChecker.CanAccessCompany(user, id)) return ServiceResult<CompanyDto>.Forbidden();

        return ServiceResult<CompanyDto>.Ok(existing);
    }

    public async Task<ServiceResult<CompanyDto>> CreateAsync(CreateCompanyDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user is null || !user.IsGlobal) return ServiceResult<CompanyDto>.Forbidden();

        var name = dto.Name.Trim();
        var code = dto.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(code))
            return ServiceResult<CompanyDto>.BadRequest("Company name and code are required.");

        if (await _companies.CodeExistsAsync(code))
            return ServiceResult<CompanyDto>.Conflict($"Company code '{code}' already exists.");

        var createAdmin = !string.IsNullOrWhiteSpace(dto.AdminEmail);
        if (createAdmin)
        {
            if (string.IsNullOrWhiteSpace(dto.AdminPassword))
                return ServiceResult<CompanyDto>.BadRequest("Admin password is required when creating initial Company Admin.");

            if (await _userRoles.EmailExistsAsync(dto.AdminEmail!.Trim()))
                return ServiceResult<CompanyDto>.Conflict($"User email '{dto.AdminEmail}' already exists.");
        }

        var entity = new Company
        {
            Id = Guid.NewGuid(),
            Name = name,
            Code = code,
            IsActive = true
        };

        await _companies.AddAsync(entity);

        if (createAdmin)
        {
            var adminUser = new User
            {
                Id = Guid.NewGuid(),
                Email = dto.AdminEmail!.Trim(),
                FullName = string.IsNullOrWhiteSpace(dto.AdminFullName) ? $"{name} Admin" : dto.AdminFullName.Trim(),
                IsActive = true
            };
            adminUser.PasswordHash = _passwordHasher.HashPassword(adminUser, dto.AdminPassword!);

            var adminRole = new UserRole
            {
                Id = Guid.NewGuid(),
                UserId = adminUser.Id,
                RoleId = 2, // COMPANY_ADMIN
                CompanyId = entity.Id,
                AssignedBy = user.UserId
            };

            await _companies.AddUserWithRoleAsync(adminUser, adminRole);
        }

        var created = await _companies.GetByIdAsync(entity.Id);
        return ServiceResult<CompanyDto>.Created(created!);
    }

    public async Task<ServiceResult<CompanyDto>> UpdateAsync(Guid id, UpdateCompanyDto dto)
    {
        var user = await _currentUser.GetAsync();
        if (user is null || !user.IsGlobal) return ServiceResult<CompanyDto>.Forbidden();

        var entity = await _companies.FindEntityAsync(id);
        if (entity is null) return ServiceResult<CompanyDto>.NotFound("Company not found.");

        var code = dto.Code.Trim().ToUpperInvariant();
        if (await _companies.CodeExistsAsync(code, id))
            return ServiceResult<CompanyDto>.Conflict($"Company code '{code}' already exists.");

        entity.Name = dto.Name.Trim();
        entity.Code = code;
        entity.IsActive = dto.IsActive;

        await _companies.UpdateAsync(entity);
        return ServiceResult<CompanyDto>.Ok((await _companies.GetByIdAsync(id))!);
    }

    public async Task<ServiceResult<bool>> DisableAsync(Guid id)
    {
        var user = await _currentUser.GetAsync();
        if (user is null || !user.IsGlobal) return ServiceResult<bool>.Forbidden();

        var entity = await _companies.FindEntityAsync(id);
        if (entity is null) return ServiceResult<bool>.NotFound("Company not found.");

        entity.IsActive = false;
        await _companies.UpdateAsync(entity);
        return ServiceResult<bool>.Ok(true);
    }
}
