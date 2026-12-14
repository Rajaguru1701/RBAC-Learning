using Dapper;
using Hris.Api.Auth;
using Hris.Api.Data;
using Hris.Api.Domain;
using Hris.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Hris.Api.Repositories;

public interface IUserRoleRepository
{
    Task<RoleMatrixDto> GetRoleMatrixAsync();
    Task<IReadOnlyList<RoleDto>> GetRolesAsync();
    Task<Role?> GetRoleByIdAsync(short roleId);
    Task<IReadOnlyList<UserDto>> GetScopedUsersAsync(CurrentUser caller);
    Task<UserDto?> GetUserByIdAsync(Guid userId);
    Task<bool> EmailExistsAsync(string email);
    Task<User> AddUserAsync(User user);
    Task<UserRole?> FindUserRoleAsync(Guid userId, Guid userRoleId);
    Task<bool> UserRoleExistsAsync(Guid userId, short roleId, Guid? companyId, Guid? branchId, Guid? departmentId);
    Task<int> CountUserRolesGrantingPermissionAsync(Guid userId, string permissionKey, Guid? excludeUserRoleId = null);
    Task AddUserRoleWithAuditAsync(UserRole userRole, AuditLog auditLog);
    Task DeleteUserRoleWithAuditAsync(UserRole userRole, AuditLog auditLog);
    Task<IReadOnlyList<AuditLogDto>> GetScopedAuditLogsAsync(CurrentUser caller);
}

public class UserRoleRepository : IUserRoleRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly AppDbContext _db;

    public UserRoleRepository(IDbConnectionFactory connectionFactory, AppDbContext db)
    {
        _connectionFactory = connectionFactory;
        _db = db;
    }

    public async Task<RoleMatrixDto> GetRoleMatrixAsync()
    {
        var roles = await GetRolesAsync();

        using var conn = _connectionFactory.CreateConnection();
        const string permSql = """
            SELECT id, key, module, description
            FROM permissions
            ORDER BY id;
            """;
        var permissions = (await conn.QueryAsync<RolePermissionItemDto>(permSql)).ToList();

        return new RoleMatrixDto(roles, permissions);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        const string roleSql = """
            SELECT id, name, scope_level, description
            FROM roles
            ORDER BY id;
            """;

        const string rpSql = """
            SELECT rp.role_id, p.key
            FROM role_permissions rp
            JOIN permissions p ON p.id = rp.permission_id
            ORDER BY rp.role_id, p.id;
            """;

        var roleRows = (await conn.QueryAsync<RoleRow>(roleSql)).ToList();
        var rpRows = (await conn.QueryAsync<RolePermRow>(rpSql)).ToList();

        var permLookup = rpRows
            .GroupBy(x => x.RoleId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.Key).ToList());

        return roleRows
            .Select(r => new RoleDto(
                r.Id,
                r.Name,
                r.ScopeLevel,
                r.Description,
                permLookup.GetValueOrDefault(r.Id, Array.Empty<string>())))
            .ToList();
    }

    public async Task<Role?> GetRoleByIdAsync(short roleId)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = "SELECT id, name, scope_level, description FROM roles WHERE id = @RoleId;";
        return await conn.QuerySingleOrDefaultAsync<Role>(sql, new { RoleId = roleId });
    }

    public async Task<IReadOnlyList<UserDto>> GetScopedUsersAsync(CurrentUser caller)
    {
        using var conn = _connectionFactory.CreateConnection();

        const string baseUserSql = """
            SELECT DISTINCT
                u.id,
                u.employee_id,
                u.email,
                u.full_name,
                u.is_active,
                u.created_at
            FROM users u
            LEFT JOIN employees e ON e.id = u.employee_id
            LEFT JOIN user_roles ur ON ur.user_id = u.id
            LEFT JOIN roles r ON r.id = ur.role_id
            """;

        List<UserRow> users;
        if (caller.IsGlobal)
        {
            users = (await conn.QueryAsync<UserRow>($"{baseUserSql} ORDER BY u.full_name, u.email;")).ToList();
        }
        else
        {
            var companyIds = caller.CompanyIds.ToArray();
            var branchIds = caller.BranchIds.ToArray();
            if (companyIds.Length == 0 && branchIds.Length == 0)
                return Array.Empty<UserDto>();

            const string scopedSql = $"""
                {baseUserSql}
                WHERE (
                    e.company_id = ANY(@CompanyIds)
                    OR ur.company_id = ANY(@CompanyIds)
                    OR e.branch_id = ANY(@BranchIds)
                    OR ur.branch_id = ANY(@BranchIds)
                )
                AND NOT EXISTS (
                    SELECT 1
                    FROM user_roles ur_hi
                    JOIN roles r_hi ON r_hi.id = ur_hi.role_id
                    WHERE ur_hi.user_id = u.id
                      AND (
                          r_hi.name = @SuperAdminRole
                          OR (@HasBranchScopeOnly = TRUE AND r_hi.name = @CompanyAdminRole)
                      )
                )
                ORDER BY u.full_name, u.email;
                """;

            users = (await conn.QueryAsync<UserRow>(scopedSql, new
            {
                CompanyIds = companyIds,
                BranchIds = branchIds,
                SuperAdminRole = RoleNames.SuperAdmin,
                CompanyAdminRole = RoleNames.CompanyAdmin,
                HasBranchScopeOnly = companyIds.Length == 0
            })).ToList();
        }

        if (users.Count == 0)
            return Array.Empty<UserDto>();

        var userIds = users.Select(u => u.Id).ToArray();
        var rolesLookup = await GetUserRolesLookupAsync(conn, userIds);

        return users.Select(u => new UserDto(
            u.Id,
            u.EmployeeId,
            u.Email,
            u.FullName,
            u.IsActive,
            u.CreatedAt,
            rolesLookup.GetValueOrDefault(u.Id, Array.Empty<UserRoleDto>()))).ToList();
    }

    public async Task<UserDto?> GetUserByIdAsync(Guid userId)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT id, employee_id, email, full_name, is_active, created_at
            FROM users
            WHERE id = @UserId;
            """;

        var user = await conn.QuerySingleOrDefaultAsync<UserRow>(sql, new { UserId = userId });
        if (user is null) return null;

        var rolesLookup = await GetUserRolesLookupAsync(conn, new[] { user.Id });
        return new UserDto(
            user.Id,
            user.EmployeeId,
            user.Email,
            user.FullName,
            user.IsActive,
            user.CreatedAt,
            rolesLookup.GetValueOrDefault(user.Id, Array.Empty<UserRoleDto>()));
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = "SELECT EXISTS (SELECT 1 FROM users WHERE LOWER(email) = LOWER(@Email));";
        return await conn.ExecuteScalarAsync<bool>(sql, new { Email = email });
    }

    public async Task<User> AddUserAsync(User user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public Task<UserRole?> FindUserRoleAsync(Guid userId, Guid userRoleId) =>
        _db.UserRoles.Include(ur => ur.Role)
            .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.Id == userRoleId);

    public async Task<bool> UserRoleExistsAsync(Guid userId, short roleId, Guid? companyId, Guid? branchId, Guid? departmentId)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM user_roles
                WHERE user_id = @UserId
                  AND role_id = @RoleId
                  AND company_id IS NOT DISTINCT FROM @CompanyId
                  AND branch_id IS NOT DISTINCT FROM @BranchId
                  AND department_id IS NOT DISTINCT FROM @DepartmentId
            );
            """;
        return await conn.ExecuteScalarAsync<bool>(sql, new
        {
            UserId = userId,
            RoleId = roleId,
            CompanyId = companyId,
            BranchId = branchId,
            DepartmentId = departmentId
        });
    }

    public async Task<int> CountUserRolesGrantingPermissionAsync(Guid userId, string permissionKey, Guid? excludeUserRoleId = null)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT COUNT(DISTINCT ur.id)
            FROM user_roles ur
            JOIN role_permissions rp ON rp.role_id = ur.role_id
            JOIN permissions p ON p.id = rp.permission_id
            WHERE ur.user_id = @UserId
              AND p.key = @PermissionKey
              AND (@ExcludeId IS NULL OR ur.id <> @ExcludeId);
            """;
        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            UserId = userId,
            PermissionKey = permissionKey,
            ExcludeId = excludeUserRoleId
        });
    }

    public async Task AddUserRoleWithAuditAsync(UserRole userRole, AuditLog auditLog)
    {
        _db.UserRoles.Add(userRole);
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteUserRoleWithAuditAsync(UserRole userRole, AuditLog auditLog)
    {
        _db.UserRoles.Remove(userRole);
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetScopedAuditLogsAsync(CurrentUser caller)
    {
        using var conn = _connectionFactory.CreateConnection();

        const string baseSql = """
            SELECT
                al.id,
                al.actor_user_id,
                actor.email AS actor_email,
                al.target_user_id,
                target.email AS target_email,
                al.action,
                r.name AS role_name,
                al.company_id,
                c.name AS company_name,
                al.branch_id,
                b.name AS branch_name,
                al.department_id,
                d.name AS department_name,
                al.details,
                al.created_at
            FROM audit_logs al
            JOIN users actor ON actor.id = al.actor_user_id
            JOIN users target ON target.id = al.target_user_id
            JOIN roles r ON r.id = al.role_id
            LEFT JOIN companies c ON c.id = al.company_id
            LEFT JOIN branches b ON b.id = al.branch_id
            LEFT JOIN departments d ON d.id = al.department_id
            """;

        if (caller.IsGlobal)
        {
            return (await conn.QueryAsync<AuditLogDto>($"{baseSql} ORDER BY al.created_at DESC LIMIT 200;")).ToList();
        }

        var companyIds = caller.CompanyIds.ToArray();
        if (companyIds.Length == 0)
            return Array.Empty<AuditLogDto>();

        const string scopedSql = $"""
            {baseSql}
            WHERE al.company_id = ANY(@CompanyIds)
            ORDER BY al.created_at DESC
            LIMIT 200;
            """;

        return (await conn.QueryAsync<AuditLogDto>(scopedSql, new { CompanyIds = companyIds })).ToList();
    }

    private static async Task<Dictionary<Guid, IReadOnlyList<UserRoleDto>>> GetUserRolesLookupAsync(
        System.Data.IDbConnection conn,
        Guid[] userIds)
    {
        const string sql = """
            SELECT
                ur.user_id,
                ur.id,
                ur.role_id,
                r.name AS role_name,
                r.scope_level,
                ur.company_id,
                c.name AS company_name,
                ur.branch_id,
                b.name AS branch_name,
                ur.department_id,
                d.name AS department_name,
                ur.assigned_at
            FROM user_roles ur
            JOIN roles r ON r.id = ur.role_id
            LEFT JOIN companies c ON c.id = ur.company_id
            LEFT JOIN branches b ON b.id = ur.branch_id
            LEFT JOIN departments d ON d.id = ur.department_id
            WHERE ur.user_id = ANY(@UserIds)
            ORDER BY r.id, ur.assigned_at;
            """;

        var rows = await conn.QueryAsync<UserRoleFlatRow>(sql, new { UserIds = userIds });
        return rows
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<UserRoleDto>)g.Select(x => new UserRoleDto(
                    x.Id,
                    x.RoleId,
                    x.RoleName,
                    x.ScopeLevel,
                    x.CompanyId,
                    x.CompanyName,
                    x.BranchId,
                    x.BranchName,
                    x.DepartmentId,
                    x.DepartmentName,
                    x.AssignedAt)).ToList());
    }

    private sealed class RoleRow
    {
        public short Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ScopeLevel { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    private sealed class RolePermRow
    {
        public short RoleId { get; set; }
        public string Key { get; set; } = string.Empty;
    }

    private sealed class UserRow
    {
        public Guid Id { get; set; }
        public Guid? EmployeeId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    private sealed class UserRoleFlatRow
    {
        public Guid UserId { get; set; }
        public Guid Id { get; set; }
        public short RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string ScopeLevel { get; set; } = string.Empty;
        public Guid? CompanyId { get; set; }
        public string? CompanyName { get; set; }
        public Guid? BranchId { get; set; }
        public string? BranchName { get; set; }
        public Guid? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public DateTimeOffset AssignedAt { get; set; }
    }
}
