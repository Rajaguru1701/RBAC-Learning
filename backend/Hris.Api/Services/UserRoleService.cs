using Hris.Api.Auth;
using Hris.Api.Domain;
using Hris.Api.Models;
using Hris.Api.Repositories;
using Microsoft.AspNetCore.Identity;

namespace Hris.Api.Services;

public interface IUserRoleService
{
    Task<RoleMatrixDto> GetRoleMatrixAsync();
    Task<IReadOnlyList<RoleDto>> GetAssignableRolesAsync();
    Task<IReadOnlyList<UserDto>> ListUsersAsync();
    Task<ServiceResult<UserDto>> CreateUserAsync(CreateUserDto dto);
    Task<ServiceResult<UserDto>> AssignRoleAsync(Guid targetUserId, AssignRoleDto dto);
    Task<ServiceResult<UserDto>> RemoveRoleAsync(Guid targetUserId, Guid userRoleId);
    Task<IReadOnlyList<AuditLogDto>> ListAuditLogsAsync();
}

public class UserRoleService : IUserRoleService
{
    private readonly IUserRoleRepository _repo;
    private readonly ICompanyRepository _companies;
    private readonly IBranchRepository _branches;
    private readonly IDepartmentRepository _departments;
    private readonly IEmployeeRepository _employees;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UserRoleService(
        IUserRoleRepository repo,
        ICompanyRepository companies,
        IBranchRepository branches,
        IDepartmentRepository departments,
        IEmployeeRepository employees,
        ICurrentUserAccessor currentUser,
        IPasswordHasher<User> passwordHasher)
    {
        _repo = repo;
        _companies = companies;
        _branches = branches;
        _departments = departments;
        _employees = employees;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
    }

    public Task<RoleMatrixDto> GetRoleMatrixAsync() => _repo.GetRoleMatrixAsync();

    public async Task<IReadOnlyList<RoleDto>> GetAssignableRolesAsync()
    {
        var caller = await _currentUser.GetAsync();
        if (caller is null || !caller.Has(Permissions.RoleAssign))
            return Array.Empty<RoleDto>();

        var callerRank = caller.HighestRank;
        var allRoles = await _repo.GetRolesAsync();
        return allRoles
            .Where(r => RoleNames.Rank.GetValueOrDefault(r.Name, 0) < callerRank)
            .ToList();
    }

    public async Task<IReadOnlyList<UserDto>> ListUsersAsync()
    {
        var caller = await _currentUser.GetAsync();
        return caller is null ? Array.Empty<UserDto>() : await _repo.GetScopedUsersAsync(caller);
    }

    public async Task<ServiceResult<UserDto>> CreateUserAsync(CreateUserDto dto)
    {
        var caller = await _currentUser.GetAsync();
        if (caller is null) return ServiceResult<UserDto>.Forbidden();

        var email = dto.Email.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(dto.Password))
            return ServiceResult<UserDto>.BadRequest("Email and password are required.");

        if (await _repo.EmailExistsAsync(email))
            return ServiceResult<UserDto>.Conflict($"User email '{email}' already exists.");

        string fullName = dto.FullName.Trim();
        if (dto.EmployeeId.HasValue)
        {
            var emp = await _employees.GetByIdAsync(dto.EmployeeId.Value);
            if (emp is null) return ServiceResult<UserDto>.NotFound("Employee not found.");

            if (!ScopeChecker.CanManageAtCompanyOrBranch(caller, emp.CompanyId, emp.BranchId))
                return ServiceResult<UserDto>.Forbidden("Cannot create a user for an employee outside your scope.");

            if (string.IsNullOrWhiteSpace(fullName))
                fullName = emp.FullName;
        }
        else if (!caller.IsGlobal && caller.CompanyIds.Count == 0)
        {
            return ServiceResult<UserDto>.BadRequest("Branch Admin must link a new user to an employee in their branch.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            EmployeeId = dto.EmployeeId,
            Email = email,
            FullName = string.IsNullOrWhiteSpace(fullName) ? email : fullName,
            IsActive = true
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        await _repo.AddUserAsync(user);
        return ServiceResult<UserDto>.Created((await _repo.GetUserByIdAsync(user.Id))!);
    }

    public async Task<ServiceResult<UserDto>> AssignRoleAsync(Guid targetUserId, AssignRoleDto dto)
    {
        var caller = await _currentUser.GetAsync();
        if (caller is null) return ServiceResult<UserDto>.Forbidden();

        var targetUser = await _repo.GetUserByIdAsync(targetUserId);
        if (targetUser is null) return ServiceResult<UserDto>.NotFound("Target user not found.");

        var role = await _repo.GetRoleByIdAsync(dto.RoleId);
        if (role is null) return ServiceResult<UserDto>.NotFound("Role not found.");

        // Rule 1: Caller can assign only roles strictly lower than their own highest rank
        var callerRank = caller.HighestRank;
        var targetRank = RoleNames.Rank.GetValueOrDefault(role.Name, 0);
        if (callerRank <= targetRank)
            return ServiceResult<UserDto>.Forbidden($"You cannot assign role '{role.Name}' because it is equal to or higher than your own rank.");

        // Rule 2 & 3: Validate scope fields match role.scope_level AND fall inside caller's scope
        var (ok, companyId, branchId, departmentId, status, error) =
            await ResolveAndValidateScopeAsync(caller, targetUser, role, dto);
        if (!ok)
        {
            return status == ServiceStatus.Forbidden
                ? ServiceResult<UserDto>.Forbidden(error!)
                : status == ServiceStatus.NotFound
                    ? ServiceResult<UserDto>.NotFound(error!)
                    : ServiceResult<UserDto>.BadRequest(error!);
        }

        if (await _repo.UserRoleExistsAsync(targetUserId, role.Id, companyId, branchId, departmentId))
            return ServiceResult<UserDto>.Conflict("This user already holds that role at the specified scope.");

        var userRole = new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = targetUserId,
            RoleId = role.Id,
            CompanyId = companyId,
            BranchId = branchId,
            DepartmentId = departmentId,
            AssignedBy = caller.UserId
        };

        var audit = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = caller.UserId,
            TargetUserId = targetUserId,
            Action = "ROLE_ASSIGNED",
            RoleId = role.Id,
            CompanyId = companyId,
            BranchId = branchId,
            DepartmentId = departmentId,
            Details = $"Assigned {role.Name} ({role.ScopeLevel})"
        };

        await _repo.AddUserRoleWithAuditAsync(userRole, audit);
        _currentUser.Invalidate(targetUserId);

        return ServiceResult<UserDto>.Ok((await _repo.GetUserByIdAsync(targetUserId))!);
    }

    public async Task<ServiceResult<UserDto>> RemoveRoleAsync(Guid targetUserId, Guid userRoleId)
    {
        var caller = await _currentUser.GetAsync();
        if (caller is null) return ServiceResult<UserDto>.Forbidden();

        var existing = await _repo.FindUserRoleAsync(targetUserId, userRoleId);
        if (existing is null || existing.Role is null)
            return ServiceResult<UserDto>.NotFound("Role assignment not found.");

        var callerRank = caller.HighestRank;
        var targetRank = RoleNames.Rank.GetValueOrDefault(existing.Role.Name, 0);
        if (callerRank <= targetRank)
            return ServiceResult<UserDto>.Forbidden($"You cannot remove role '{existing.Role.Name}'.");

        if (!IsAssignmentScopeInsideCaller(caller, existing.CompanyId, existing.BranchId))
            return ServiceResult<UserDto>.Forbidden("Cannot remove a role assignment outside your scope.");

        // Prevent removing own last admin role (role.assign)
        if (targetUserId == caller.UserId)
        {
            var remainingAdminRoles = await _repo.CountUserRolesGrantingPermissionAsync(
                caller.UserId, Permissions.RoleAssign, excludeUserRoleId: userRoleId);
            if (remainingAdminRoles == 0)
                return ServiceResult<UserDto>.BadRequest("Cannot remove your own last administrative role.");
        }

        var audit = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = caller.UserId,
            TargetUserId = targetUserId,
            Action = "ROLE_REMOVED",
            RoleId = existing.RoleId,
            CompanyId = existing.CompanyId,
            BranchId = existing.BranchId,
            DepartmentId = existing.DepartmentId,
            Details = $"Removed {existing.Role.Name} ({existing.Role.ScopeLevel})"
        };

        await _repo.DeleteUserRoleWithAuditAsync(existing, audit);
        _currentUser.Invalidate(targetUserId);

        return ServiceResult<UserDto>.Ok((await _repo.GetUserByIdAsync(targetUserId))!);
    }

    public async Task<IReadOnlyList<AuditLogDto>> ListAuditLogsAsync()
    {
        var caller = await _currentUser.GetAsync();
        return caller is null ? Array.Empty<AuditLogDto>() : await _repo.GetScopedAuditLogsAsync(caller);
    }

    private async Task<(bool Ok, Guid? CompanyId, Guid? BranchId, Guid? DepartmentId, ServiceStatus Status, string? Error)>
        ResolveAndValidateScopeAsync(CurrentUser caller, UserDto targetUser, Role role, AssignRoleDto dto)
    {
        switch (role.ScopeLevel)
        {
            case ScopeLevels.Global:
                if (dto.CompanyId.HasValue || dto.BranchId.HasValue || dto.DepartmentId.HasValue)
                    return (false, null, null, null, ServiceStatus.BadRequest, "Global role cannot have company, branch, or department scope.");
                return (true, null, null, null, ServiceStatus.Ok, null);

            case ScopeLevels.Company:
                if (!dto.CompanyId.HasValue || dto.BranchId.HasValue || dto.DepartmentId.HasValue)
                    return (false, null, null, null, ServiceStatus.BadRequest, "Company role requires only CompanyId.");
                var company = await _companies.GetByIdAsync(dto.CompanyId.Value);
                if (company is null)
                    return (false, null, null, null, ServiceStatus.NotFound, "Company not found.");
                if (!ScopeChecker.CanAccessCompany(caller, company.Id))
                    return (false, null, null, null, ServiceStatus.Forbidden, "Target company is outside your scope.");
                return (true, company.Id, null, null, ServiceStatus.Ok, null);

            case ScopeLevels.Branch:
                if (!dto.BranchId.HasValue || dto.DepartmentId.HasValue)
                    return (false, null, null, null, ServiceStatus.BadRequest, "Branch role requires BranchId and no DepartmentId.");
                var branch = await _branches.GetByIdAsync(dto.BranchId.Value);
                if (branch is null)
                    return (false, null, null, null, ServiceStatus.NotFound, "Branch not found.");
                if (dto.CompanyId.HasValue && dto.CompanyId.Value != branch.CompanyId)
                    return (false, null, null, null, ServiceStatus.BadRequest, "Branch does not belong to the specified CompanyId.");
                if (!ScopeChecker.CanAccessBranch(caller, branch.CompanyId, branch.Id))
                    return (false, null, null, null, ServiceStatus.Forbidden, "Target branch is outside your scope.");
                return (true, branch.CompanyId, branch.Id, null, ServiceStatus.Ok, null);

            case ScopeLevels.Department:
                if (!dto.DepartmentId.HasValue)
                    return (false, null, null, null, ServiceStatus.BadRequest, "Department role requires DepartmentId.");
                var dept = await _departments.GetByIdAsync(dto.DepartmentId.Value);
                if (dept is null)
                    return (false, null, null, null, ServiceStatus.NotFound, "Department not found.");
                if (dto.BranchId.HasValue && dto.BranchId.Value != dept.BranchId)
                    return (false, null, null, null, ServiceStatus.BadRequest, "Department does not belong to the specified BranchId.");
                if (dto.CompanyId.HasValue && dto.CompanyId.Value != dept.CompanyId)
                    return (false, null, null, null, ServiceStatus.BadRequest, "Department does not belong to the specified CompanyId.");
                if (!ScopeChecker.CanManageAtCompanyOrBranch(caller, dept.CompanyId, dept.BranchId))
                    return (false, null, null, null, ServiceStatus.Forbidden, "Target department is outside your scope.");
                return (true, dept.CompanyId, dept.BranchId, dept.Id, ServiceStatus.Ok, null);

            case ScopeLevels.Self:
                if (dto.CompanyId.HasValue || dto.BranchId.HasValue || dto.DepartmentId.HasValue)
                    return (false, null, null, null, ServiceStatus.BadRequest, "Self role does not accept manual scope fields.");
                if (targetUser.EmployeeId.HasValue)
                {
                    var emp = await _employees.GetByIdAsync(targetUser.EmployeeId.Value);
                    if (emp is not null)
                    {
                        if (!ScopeChecker.CanManageAtCompanyOrBranch(caller, emp.CompanyId, emp.BranchId))
                            return (false, null, null, null, ServiceStatus.Forbidden, "Target user's employee record is outside your scope.");
                        return (true, emp.CompanyId, emp.BranchId, emp.DepartmentId, ServiceStatus.Ok, null);
                    }
                }
                return (true, null, null, null, ServiceStatus.Ok, null);

            default:
                return (false, null, null, null, ServiceStatus.BadRequest, $"Unknown scope level '{role.ScopeLevel}'.");
        }
    }

    private static bool IsAssignmentScopeInsideCaller(CurrentUser caller, Guid? companyId, Guid? branchId)
    {
        if (caller.IsGlobal) return true;
        if (companyId.HasValue && caller.CompanyIds.Contains(companyId.Value)) return true;
        if (branchId.HasValue && caller.BranchIds.Contains(branchId.Value)) return true;
        return false;
    }
}
