using Dapper;
using Hris.Api.Auth;
using Hris.Api.Data;
using Hris.Api.Domain;
using Hris.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Hris.Api.Repositories;

public interface IEmployeeRepository
{
    Task<IReadOnlyList<EmployeeDto>> GetScopedAsync(CurrentUser user);
    Task<EmployeeDto?> GetByIdAsync(Guid id);
    Task<bool> CodeExistsInCompanyAsync(Guid companyId, string employeeCode, Guid? excludeId = null);
    Task<Employee> AddAsync(Employee employee);
    Task<Employee?> FindEntityAsync(Guid id);
    Task UpdateAsync(Employee employee);
}

public class EmployeeRepository : IEmployeeRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly AppDbContext _db;

    public EmployeeRepository(IDbConnectionFactory connectionFactory, AppDbContext db)
    {
        _connectionFactory = connectionFactory;
        _db = db;
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetScopedAsync(CurrentUser user)
    {
        using var conn = _connectionFactory.CreateConnection();

        const string baseSql = """
            SELECT
                e.id,
                e.company_id,
                c.name AS company_name,
                e.branch_id,
                b.name AS branch_name,
                e.department_id,
                d.name AS department_name,
                e.employee_code,
                e.full_name,
                e.email,
                e.designation,
                e.join_date,
                e.is_active,
                e.created_at
            FROM employees e
            JOIN companies c ON c.id = e.company_id
            JOIN branches b ON b.id = e.branch_id
            JOIN departments d ON d.id = e.department_id
            """;

        if (user.IsGlobal)
        {
            return (await conn.QueryAsync<EmployeeDto>($"{baseSql} ORDER BY c.name, b.name, d.name, e.full_name;")).ToList();
        }

        var companyIds = user.CompanyIds.ToArray();
        var branchIds = user.BranchIds.ToArray();
        var deptIds = user.DepartmentIds.ToArray();
        var selfId = user.EmployeeId;

        if (companyIds.Length == 0 && branchIds.Length == 0 && deptIds.Length == 0 && !selfId.HasValue)
            return Array.Empty<EmployeeDto>();

        const string scopedSql = $"""
            {baseSql}
            WHERE e.company_id = ANY(@CompanyIds)
               OR e.branch_id = ANY(@BranchIds)
               OR e.department_id = ANY(@DeptIds)
               OR (@SelfId IS NOT NULL AND e.id = @SelfId)
            ORDER BY c.name, b.name, d.name, e.full_name;
            """;

        return (await conn.QueryAsync<EmployeeDto>(scopedSql, new
        {
            CompanyIds = companyIds,
            BranchIds = branchIds,
            DeptIds = deptIds,
            SelfId = selfId
        })).ToList();
    }

    public async Task<EmployeeDto?> GetByIdAsync(Guid id)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT
                e.id,
                e.company_id,
                c.name AS company_name,
                e.branch_id,
                b.name AS branch_name,
                e.department_id,
                d.name AS department_name,
                e.employee_code,
                e.full_name,
                e.email,
                e.designation,
                e.join_date,
                e.is_active,
                e.created_at
            FROM employees e
            JOIN companies c ON c.id = e.company_id
            JOIN branches b ON b.id = e.branch_id
            JOIN departments d ON d.id = e.department_id
            WHERE e.id = @Id;
            """;
        return await conn.QuerySingleOrDefaultAsync<EmployeeDto>(sql, new { Id = id });
    }

    public async Task<bool> CodeExistsInCompanyAsync(Guid companyId, string employeeCode, Guid? excludeId = null)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM employees
                WHERE company_id = @CompanyId
                  AND LOWER(employee_code) = LOWER(@EmployeeCode)
                  AND (@ExcludeId IS NULL OR id <> @ExcludeId)
            );
            """;
        return await conn.ExecuteScalarAsync<bool>(sql, new { CompanyId = companyId, EmployeeCode = employeeCode, ExcludeId = excludeId });
    }

    public async Task<Employee> AddAsync(Employee employee)
    {
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();
        return employee;
    }

    public Task<Employee?> FindEntityAsync(Guid id) =>
        _db.Employees.FirstOrDefaultAsync(e => e.Id == id);

    public async Task UpdateAsync(Employee employee)
    {
        _db.Employees.Update(employee);
        await _db.SaveChangesAsync();
    }
}
