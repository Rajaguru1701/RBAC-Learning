using Dapper;
using Hris.Api.Auth;
using Hris.Api.Data;
using Hris.Api.Domain;
using Hris.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Hris.Api.Repositories;

public interface IBranchRepository
{
    Task<IReadOnlyList<BranchDto>> GetScopedAsync(CurrentUser user, Guid? companyId = null);
    Task<BranchDto?> GetByIdAsync(Guid id);
    Task<bool> NameExistsInCompanyAsync(Guid companyId, string name, Guid? excludeId = null);
    Task<Branch> AddAsync(Branch branch);
    Task<Branch?> FindEntityAsync(Guid id);
    Task UpdateAsync(Branch branch);
}

public class BranchRepository : IBranchRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly AppDbContext _db;

    public BranchRepository(IDbConnectionFactory connectionFactory, AppDbContext db)
    {
        _connectionFactory = connectionFactory;
        _db = db;
    }

    public async Task<IReadOnlyList<BranchDto>> GetScopedAsync(CurrentUser user, Guid? companyId = null)
    {
        using var conn = _connectionFactory.CreateConnection();

        const string baseSql = """
            SELECT
                b.id,
                b.company_id,
                c.name AS company_name,
                b.name,
                b.city,
                b.is_active,
                b.created_at
            FROM branches b
            JOIN companies c ON c.id = b.company_id
            """;

        if (user.IsGlobal)
        {
            var sql = companyId.HasValue
                ? $"{baseSql} WHERE b.company_id = @CompanyId ORDER BY c.name, b.name;"
                : $"{baseSql} ORDER BY c.name, b.name;";
            return (await conn.QueryAsync<BranchDto>(sql, new { CompanyId = companyId })).ToList();
        }

        var companyIds = user.CompanyIds.ToArray();
        var branchIds = user.BranchIds.ToArray();
        if (companyIds.Length == 0 && branchIds.Length == 0)
            return Array.Empty<BranchDto>();

        const string scopedSql = $"""
            {baseSql}
            WHERE (b.company_id = ANY(@CompanyIds) OR b.id = ANY(@BranchIds))
              AND (@CompanyId IS NULL OR b.company_id = @CompanyId)
            ORDER BY c.name, b.name;
            """;

        return (await conn.QueryAsync<BranchDto>(scopedSql, new
        {
            CompanyIds = companyIds,
            BranchIds = branchIds,
            CompanyId = companyId
        })).ToList();
    }

    public async Task<BranchDto?> GetByIdAsync(Guid id)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT
                b.id,
                b.company_id,
                c.name AS company_name,
                b.name,
                b.city,
                b.is_active,
                b.created_at
            FROM branches b
            JOIN companies c ON c.id = b.company_id
            WHERE b.id = @Id;
            """;
        return await conn.QuerySingleOrDefaultAsync<BranchDto>(sql, new { Id = id });
    }

    public async Task<bool> NameExistsInCompanyAsync(Guid companyId, string name, Guid? excludeId = null)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM branches
                WHERE company_id = @CompanyId
                  AND LOWER(name) = LOWER(@Name)
                  AND (@ExcludeId IS NULL OR id <> @ExcludeId)
            );
            """;
        return await conn.ExecuteScalarAsync<bool>(sql, new { CompanyId = companyId, Name = name, ExcludeId = excludeId });
    }

    public async Task<Branch> AddAsync(Branch branch)
    {
        _db.Branches.Add(branch);
        await _db.SaveChangesAsync();
        return branch;
    }

    public Task<Branch?> FindEntityAsync(Guid id) =>
        _db.Branches.FirstOrDefaultAsync(b => b.Id == id);

    public async Task UpdateAsync(Branch branch)
    {
        _db.Branches.Update(branch);
        await _db.SaveChangesAsync();
    }
}
