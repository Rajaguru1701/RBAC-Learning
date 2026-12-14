using Dapper;
using Hris.Api.Auth;
using Hris.Api.Data;
using Hris.Api.Domain;
using Hris.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Hris.Api.Repositories;

public interface ICompanyRepository
{
    Task<IReadOnlyList<CompanyDto>> GetScopedAsync(CurrentUser user);
    Task<CompanyDto?> GetByIdAsync(Guid id);
    Task<bool> CodeExistsAsync(string code, Guid? excludeId = null);
    Task<Company> AddAsync(Company company);
    Task<Company?> FindEntityAsync(Guid id);
    Task UpdateAsync(Company company);
    Task AddUserWithRoleAsync(User user, UserRole userRole);
}

public class CompanyRepository : ICompanyRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly AppDbContext _db;

    public CompanyRepository(IDbConnectionFactory connectionFactory, AppDbContext db)
    {
        _connectionFactory = connectionFactory;
        _db = db;
    }

    public async Task<IReadOnlyList<CompanyDto>> GetScopedAsync(CurrentUser user)
    {
        using var conn = _connectionFactory.CreateConnection();

        if (user.IsGlobal)
        {
            const string allSql = """
                SELECT id, name, code, is_active, created_at
                FROM companies
                ORDER BY name;
                """;
            return (await conn.QueryAsync<CompanyDto>(allSql)).ToList();
        }

        var companyIds = user.CompanyIds.ToArray();
        if (companyIds.Length == 0)
            return Array.Empty<CompanyDto>();

        const string scopedSql = """
            SELECT id, name, code, is_active, created_at
            FROM companies
            WHERE id = ANY(@CompanyIds)
            ORDER BY name;
            """;

        return (await conn.QueryAsync<CompanyDto>(scopedSql, new { CompanyIds = companyIds })).ToList();
    }

    public async Task<CompanyDto?> GetByIdAsync(Guid id)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT id, name, code, is_active, created_at
            FROM companies
            WHERE id = @Id;
            """;
        return await conn.QuerySingleOrDefaultAsync<CompanyDto>(sql, new { Id = id });
    }

    public async Task<bool> CodeExistsAsync(string code, Guid? excludeId = null)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM companies
                WHERE LOWER(code) = LOWER(@Code)
                  AND (@ExcludeId IS NULL OR id <> @ExcludeId)
            );
            """;
        return await conn.ExecuteScalarAsync<bool>(sql, new { Code = code, ExcludeId = excludeId });
    }

    public async Task<Company> AddAsync(Company company)
    {
        _db.Companies.Add(company);
        await _db.SaveChangesAsync();
        return company;
    }

    public Task<Company?> FindEntityAsync(Guid id) =>
        _db.Companies.FirstOrDefaultAsync(c => c.Id == id);

    public async Task UpdateAsync(Company company)
    {
        _db.Companies.Update(company);
        await _db.SaveChangesAsync();
    }

    public async Task AddUserWithRoleAsync(User user, UserRole userRole)
    {
        _db.Users.Add(user);
        _db.UserRoles.Add(userRole);
        await _db.SaveChangesAsync();
    }
}
