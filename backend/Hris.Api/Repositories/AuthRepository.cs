using Dapper;
using Hris.Api.Data;
using Hris.Api.Domain;

namespace Hris.Api.Repositories;

public interface IAuthRepository
{
    Task<User?> GetUserByEmailAsync(string email);
}

public class AuthRepository : IAuthRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public AuthRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        using var conn = _connectionFactory.CreateConnection();
        const string sql = """
            SELECT id, employee_id, email, full_name, password_hash, is_active, created_at
            FROM users
            WHERE LOWER(email) = LOWER(@Email)
            LIMIT 1;
            """;
        return await conn.QuerySingleOrDefaultAsync<User>(sql, new { Email = email });
    }
}
