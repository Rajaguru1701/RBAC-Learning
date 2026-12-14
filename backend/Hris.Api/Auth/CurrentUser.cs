using System.Security.Claims;
using Dapper;
using Hris.Api.Data;
using Hris.Api.Domain;
using Microsoft.Extensions.Caching.Memory;

namespace Hris.Api.Auth;

public record UserScope(
    Guid UserRoleId,
    string Role,
    string ScopeLevel,
    Guid? CompanyId,
    string? CompanyName,
    Guid? BranchId,
    string? BranchName,
    Guid? DepartmentId,
    string? DepartmentName);

public class CurrentUser
{
    public Guid UserId { get; init; }
    public Guid? EmployeeId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public List<UserScope> Scopes { get; init; } = new();
    public HashSet<string> Permissions { get; init; } = new(StringComparer.Ordinal);

    public bool Has(string permission) => IsActive && Permissions.Contains(permission);
    public bool IsGlobal => Scopes.Any(s => s.ScopeLevel == ScopeLevels.Global);

    public int HighestRank => Scopes
        .Select(s => RoleNames.Rank.GetValueOrDefault(s.Role, 0))
        .DefaultIfEmpty(0)
        .Max();

    public IReadOnlyList<Guid> CompanyIds => Scopes
        .Where(s => s.ScopeLevel == ScopeLevels.Company && s.CompanyId.HasValue)
        .Select(s => s.CompanyId!.Value)
        .Distinct()
        .ToList();

    public IReadOnlyList<Guid> BranchIds => Scopes
        .Where(s => s.ScopeLevel == ScopeLevels.Branch && s.BranchId.HasValue)
        .Select(s => s.BranchId!.Value)
        .Distinct()
        .ToList();

    public IReadOnlyList<Guid> DepartmentIds => Scopes
        .Where(s => s.ScopeLevel == ScopeLevels.Department && s.DepartmentId.HasValue)
        .Select(s => s.DepartmentId!.Value)
        .Distinct()
        .ToList();
}

public interface ICurrentUserAccessor
{
    Task<CurrentUser?> GetAsync();
    void Invalidate(Guid userId);
}

public class CurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly IMemoryCache _cache;

    public CurrentUserAccessor(
        IHttpContextAccessor httpContextAccessor,
        IDbConnectionFactory connectionFactory,
        IMemoryCache cache)
    {
        _httpContextAccessor = httpContextAccessor;
        _connectionFactory = connectionFactory;
        _cache = cache;
    }

    public async Task<CurrentUser?> GetAsync()
    {
        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
            return null;

        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? principal.FindFirstValue("sub");

        if (!Guid.TryParse(sub, out var userId))
            return null;

        var cacheKey = GetCacheKey(userId);
        if (_cache.TryGetValue(cacheKey, out CurrentUser? cached) && cached is not null)
            return cached;

        using var conn = _connectionFactory.CreateConnection();

        const string userSql = """
            SELECT id, employee_id, email, full_name, is_active
            FROM users
            WHERE id = @UserId;
            """;

        var userRow = await conn.QuerySingleOrDefaultAsync<UserRow>(userSql, new { UserId = userId });
        if (userRow is null)
            return null;

        const string scopesSql = """
            SELECT
                ur.id AS user_role_id,
                r.name AS role,
                r.scope_level,
                ur.company_id,
                c.name AS company_name,
                ur.branch_id,
                b.name AS branch_name,
                ur.department_id,
                d.name AS department_name
            FROM user_roles ur
            JOIN roles r ON r.id = ur.role_id
            LEFT JOIN companies c ON c.id = ur.company_id
            LEFT JOIN branches b ON b.id = ur.branch_id
            LEFT JOIN departments d ON d.id = ur.department_id
            WHERE ur.user_id = @UserId
            ORDER BY r.id;
            """;

        var scopes = (await conn.QueryAsync<UserScope>(scopesSql, new { UserId = userId })).ToList();

        const string permSql = """
            SELECT DISTINCT p.key
            FROM user_roles ur
            JOIN role_permissions rp ON rp.role_id = ur.role_id
            JOIN permissions p ON p.id = rp.permission_id
            WHERE ur.user_id = @UserId;
            """;

        var perms = (await conn.QueryAsync<string>(permSql, new { UserId = userId }))
            .ToHashSet(StringComparer.Ordinal);

        var current = new CurrentUser
        {
            UserId = userRow.Id,
            EmployeeId = userRow.EmployeeId,
            Email = userRow.Email,
            FullName = userRow.FullName,
            IsActive = userRow.IsActive,
            Scopes = scopes,
            Permissions = perms
        };

        _cache.Set(cacheKey, current, TimeSpan.FromMinutes(5));
        return current;
    }

    public void Invalidate(Guid userId) => _cache.Remove(GetCacheKey(userId));

    private static string GetCacheKey(Guid userId) => $"current_user:{userId}";

    private sealed class UserRow
    {
        public Guid Id { get; set; }
        public Guid? EmployeeId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
