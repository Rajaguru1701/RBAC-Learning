using Hris.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Hris.Api.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        await EnsureDatabaseExistsAsync(connStr, logger);

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        var schemaPath = Path.Combine(AppContext.BaseDirectory, "Database", "001_schema.sql");
        if (!File.Exists(schemaPath))
        {
            schemaPath = Path.Combine(Directory.GetCurrentDirectory(), "Database", "001_schema.sql");
        }

        var sql = await File.ReadAllTextAsync(schemaPath);
        await db.Database.ExecuteSqlRawAsync(sql);

        if (await db.Companies.AnyAsync())
        {
            return;
        }

        await SeedDemoDataAsync(db, hasher);
        logger.LogInformation("Seeded demo HRIS companies, branches, departments, employees, and RBAC users.");
    }

    private static async Task EnsureDatabaseExistsAsync(string connStr, ILogger logger)
    {
        var builder = new NpgsqlConnectionStringBuilder(connStr);
        var targetDb = builder.Database;
        if (string.IsNullOrWhiteSpace(targetDb)) return;

        builder.Database = "postgres";
        await using var conn = new NpgsqlConnection(builder.ConnectionString);
        await conn.OpenAsync();

        await using var checkCmd = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", conn);
        checkCmd.Parameters.AddWithValue("name", targetDb);
        var exists = await checkCmd.ExecuteScalarAsync();
        if (exists is null)
        {
            logger.LogInformation("Creating PostgreSQL database {Database}...", targetDb);
            var safeDbName = targetDb.Replace("\"", "\"\"");
            await using var createCmd = new NpgsqlCommand($"CREATE DATABASE \"{safeDbName}\"", conn);
            await createCmd.ExecuteNonQueryAsync();
        }
    }

    private static async Task SeedDemoDataAsync(AppDbContext db, IPasswordHasher<User> hasher)
    {
        var acme = new Company { Id = Guid.NewGuid(), Name = "ACME Corp", Code = "ACME" };
        var globex = new Company { Id = Guid.NewGuid(), Name = "Globex Inc", Code = "GLOBEX" };
        db.Companies.AddRange(acme, globex);

        var chennai = new Branch { Id = Guid.NewGuid(), CompanyId = acme.Id, Name = "Chennai", City = "Chennai" };
        var mumbai = new Branch { Id = Guid.NewGuid(), CompanyId = acme.Id, Name = "Mumbai", City = "Mumbai" };
        var bengaluru = new Branch { Id = Guid.NewGuid(), CompanyId = globex.Id, Name = "Bengaluru", City = "Bengaluru" };
        db.Branches.AddRange(chennai, mumbai, bengaluru);

        var chennaiIt = new Department { Id = Guid.NewGuid(), BranchId = chennai.Id, Name = "IT" };
        var chennaiHr = new Department { Id = Guid.NewGuid(), BranchId = chennai.Id, Name = "HR" };
        var mumbaiIt = new Department { Id = Guid.NewGuid(), BranchId = mumbai.Id, Name = "IT" };
        var mumbaiFin = new Department { Id = Guid.NewGuid(), BranchId = mumbai.Id, Name = "Finance" };
        var globexEng = new Department { Id = Guid.NewGuid(), BranchId = bengaluru.Id, Name = "Engineering" };
        db.Departments.AddRange(chennaiIt, chennaiHr, mumbaiIt, mumbaiFin, globexEng);

        var priyaEmp = NewEmp(acme.Id, chennai.Id, chennaiIt.Id, "EMP-001", "Priya S", "priya@acme.com", "IT Manager");
        var arunEmp = NewEmp(acme.Id, chennai.Id, chennaiIt.Id, "EMP-002", "Arun M", "arun@acme.com", "Software Engineer");
        var karthikEmp = NewEmp(acme.Id, chennai.Id, chennaiIt.Id, "EMP-003", "Karthik R", "karthik@acme.com", "QA Engineer");

        var raviEmp = NewEmp(acme.Id, chennai.Id, chennaiHr.Id, "EMP-004", "Ravi Kumar", "ravi@acme.com", "Chennai Branch Head");
        var deepaEmp = NewEmp(acme.Id, chennai.Id, chennaiHr.Id, "EMP-005", "Deepa V", "deepa@acme.com", "HR Specialist");
        var sureshEmp = NewEmp(acme.Id, chennai.Id, chennaiHr.Id, "EMP-006", "Suresh N", "suresh@acme.com", "Recruiter");

        var vikramEmp = NewEmp(acme.Id, mumbai.Id, mumbaiIt.Id, "EMP-007", "Vikram P", "vikram@acme.com", "Tech Lead");
        var ananyaEmp = NewEmp(acme.Id, mumbai.Id, mumbaiIt.Id, "EMP-008", "Ananya B", "ananya@acme.com", "Backend Engineer");
        var rohanEmp = NewEmp(acme.Id, mumbai.Id, mumbaiIt.Id, "EMP-009", "Rohan D", "rohan@acme.com", "DevOps Engineer");

        var nehaEmp = NewEmp(acme.Id, mumbai.Id, mumbaiFin.Id, "EMP-010", "Neha T", "neha@acme.com", "Senior Accountant");
        var amitEmp = NewEmp(acme.Id, mumbai.Id, mumbaiFin.Id, "EMP-011", "Amit G", "amit@acme.com", "Financial Analyst");
        var poojaEmp = NewEmp(acme.Id, mumbai.Id, mumbaiFin.Id, "EMP-012", "Pooja L", "pooja@acme.com", "Payroll Specialist");

        var kiranEmp = NewEmp(globex.Id, bengaluru.Id, globexEng.Id, "GLX-001", "Kiran S", "kiran@globex.com", "Principal Engineer");
        var divyaEmp = NewEmp(globex.Id, bengaluru.Id, globexEng.Id, "GLX-002", "Divya R", "divya@globex.com", "Frontend Engineer");

        db.Employees.AddRange(
            priyaEmp, arunEmp, karthikEmp,
            raviEmp, deepaEmp, sureshEmp,
            vikramEmp, ananyaEmp, rohanEmp,
            nehaEmp, amitEmp, poojaEmp,
            kiranEmp, divyaEmp);

        var superAdmin = NewUser("root@platform.com", "Platform Super Admin", null, hasher);
        var acmeCeo = NewUser("ceo@acme.com", "ACME Company Admin", null, hasher);
        var raviUser = NewUser("ravi@acme.com", "Ravi Kumar", raviEmp.Id, hasher);
        var priyaUser = NewUser("priya@acme.com", "Priya S", priyaEmp.Id, hasher);
        var arunUser = NewUser("arun@acme.com", "Arun M", arunEmp.Id, hasher);
        var globexAdmin = NewUser("admin@globex.com", "Globex Company Admin", null, hasher);

        db.Users.AddRange(superAdmin, acmeCeo, raviUser, priyaUser, arunUser, globexAdmin);

        db.UserRoles.AddRange(
            new UserRole { Id = Guid.NewGuid(), UserId = superAdmin.Id, RoleId = 1, AssignedBy = superAdmin.Id },
            new UserRole { Id = Guid.NewGuid(), UserId = acmeCeo.Id, RoleId = 2, CompanyId = acme.Id, AssignedBy = superAdmin.Id },
            new UserRole { Id = Guid.NewGuid(), UserId = raviUser.Id, RoleId = 3, CompanyId = acme.Id, BranchId = chennai.Id, AssignedBy = acmeCeo.Id },
            new UserRole { Id = Guid.NewGuid(), UserId = priyaUser.Id, RoleId = 4, CompanyId = acme.Id, BranchId = chennai.Id, DepartmentId = chennaiIt.Id, AssignedBy = raviUser.Id },
            new UserRole { Id = Guid.NewGuid(), UserId = arunUser.Id, RoleId = 5, CompanyId = acme.Id, BranchId = chennai.Id, DepartmentId = chennaiIt.Id, AssignedBy = raviUser.Id },
            new UserRole { Id = Guid.NewGuid(), UserId = globexAdmin.Id, RoleId = 2, CompanyId = globex.Id, AssignedBy = superAdmin.Id }
        );

        await db.SaveChangesAsync();
    }

    private static Employee NewEmp(Guid companyId, Guid branchId, Guid deptId, string code, string name, string email, string designation) =>
        new()
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            BranchId = branchId,
            DepartmentId = deptId,
            EmployeeCode = code,
            FullName = name,
            Email = email,
            Designation = designation,
            JoinDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
            IsActive = true
        };

    private static User NewUser(string email, string fullName, Guid? employeeId, IPasswordHasher<User> hasher)
    {
        var u = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = fullName,
            EmployeeId = employeeId,
            IsActive = true
        };
        u.PasswordHash = hasher.HashPassword(u, "Password@123");
        return u;
    }
}
