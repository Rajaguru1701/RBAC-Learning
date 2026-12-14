using Dapper;
using Hris.Api.Auth;
using Hris.Api.Data;
using Hris.Api.Domain;
using Hris.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Hris.Api.Repositories;

public interface IDepartmentRepository
{
    Task<IReadOnlyList<DepartmentDto>> GetScopedAsync(CurrentUser user, Guid? branchId = null);
    Task<DepartmentDto?> GetByIdAsync(Guid id);
    Task<bool> NameExistsInBranchAsync(Guid branchId, string name, Guid? excludeId = null);
    Task<Department> AddAsync(Department department);
    Task<Department?> FindEntityAsync(Guid id);
    Task UpdateAsync(Department department);
}

public class DepartmentRepository : IDepartmentRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly AppDbContext _db;

    public DepartmentRepository(IDbConnectionFactory connectionFactory, AppDbContext db)
    {
        _connectionFactory = connectionFactory;
        _db = db;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetScopedAsync(CurrentUser user, Guid? branchId = null)
    {
        using var conn = _connectionFactory.CreateConnection();

        const string baseSql = """
            SELECT
                d.id,
                d.branch_id,
                b.name AS branch_name,
                b.company_id,
                c.name AS company_name,
                d.name,
                d.is_active,
                d.created_at
            FROM departments d
            JOIN branches b ON b.id = d.branch_id
            JOIN companies c ON c.id = b.company_id
            """;

        if (user.IsGlobal)
        {
            var sql = branchId.HasValue
                ? $"{baseSql} WHERE d.branch_id = @BranchId ORDER BY c.name, b.name, d.name;"
                : $"{baseSql} ORDER BY c.name, b.name, d.name;";
            return (await conn.QueryAsync<DepartmentDto>(sql, new { BranchId = branchId })).ToList();
        }

        var companyIds = user.CompanyIds.ToArray();
        var branchIds = user.BranchIds.ToArray();
        var deptIds = user.DepartmentIds.ToArray();
        if (companyIds.Length == 0 && branchIds.Length == 0 && deptIds.Length == 0)
            return Array.Empty<DepartmentDto>();

        const string scopedSql = $"""
            {baseSql}
            WHERE (b.company_id = ANY(@CompanyIds) OR d.branch_id = ANY(@BranchIds) OR d.id = ANY(@DeptIds))
              AND (@BranchId IS NULL OR d.branch_id = @BranchId)
            ORDER BY c.name, b.name, d.name;
            """;

        return (await conn.QueryAsync<DepartmentDto>(scopedSql, new
        {
            CompanyIds = companyIds,
            BranchIds = branchIds,
            DeptIds = deptIds,
            BranchId = branchId
        })).ToList();
    }

    public async Task<DepartmentDto?> GetByIdAsync(Guid id)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT
                d.id,
                d.branch_id,
                b.name AS branch_name,
                b.company_id,
                c.name AS company_name,
                d.name,
                d.is_active,
                d.created_at
            FROM departments d
            JOIN branches b ON b.id = d.branch_id
            JOIN companies c ON c.id = b.company_id
            WHERE d.id = @Id;
            """;
        return await conn.QuerySingleOrDefaultAsync<DepartmentDto>(sql, new { Id = id });
    }

    public async Task<bool> NameExistsInBranchAsync(Guid branchId, string name, Guid? excludeId = null)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM departments
                WHERE branch_id = @BranchId
                  AND LOWER(name) = LOWER(@Name)
                  AND (@ExcludeId IS NULL OR id <> @ExcludeId)
            );
            """;
        return await conn.ExecuteScalarAsync<bool>(sql, new { BranchId = branchId, Name = name, ExcludeId = excludeId });
    }

    public async Task<Department> AddAsync(Department department)
    {
        _db.Departments.Add(department);
        await _db.SaveChangesAsync();
        return department;
    }

    public Task<Department?> FindEntityAsync(Guid id) =>
        _db.Departments.FirstOrDefaultAsync(d => d.Id == id);

    public async Task UpdateAsync(Department department)
    {
        _db.Departments.Update(department);
        await _db.SaveChangesAsync();
    }
}
