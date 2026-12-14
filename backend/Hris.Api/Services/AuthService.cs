using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Hris.Api.Auth;
using Hris.Api.Domain;
using Hris.Api.Models;
using Hris.Api.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Hris.Api.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
    Task<MeResponse?> GetMeAsync();
}

public class AuthService : IAuthService
{
    private readonly IAuthRepository _authRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ICurrentUserAccessor _currentUserAccessor;
    private readonly IConfiguration _configuration;

    public AuthService(
        IAuthRepository authRepository,
        IPasswordHasher<User> passwordHasher,
        ICurrentUserAccessor currentUserAccessor,
        IConfiguration configuration)
    {
        _authRepository = authRepository;
        _passwordHasher = passwordHasher;
        _currentUserAccessor = currentUserAccessor;
        _configuration = configuration;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _authRepository.GetUserByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
            return null;

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            return null;

        var key = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is missing.");
        var issuer = _configuration["Jwt:Issuer"] ?? "Hris.Api";
        var audience = _configuration["Jwt:Audience"] ?? "Hris.Web";
        var expiresMinutes = int.TryParse(_configuration["Jwt:ExpiresMinutes"], out var m) ? m : 480;

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(expiresMinutes);

        // Keep JWT small: identity only; permissions are loaded from DB/cache
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email)
        };

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var jwt = new JwtSecurityTokenHandler().WriteToken(token);
        return new LoginResponse(jwt, expiresAt);
    }

    public async Task<MeResponse?> GetMeAsync()
    {
        var current = await _currentUserAccessor.GetAsync();
        if (current is null || !current.IsActive)
            return null;

        var roles = current.Scopes
            .Select(s => new MeRoleDto(
                s.UserRoleId,
                s.Role,
                s.ScopeLevel,
                s.CompanyId,
                s.CompanyName,
                s.BranchId,
                s.BranchName,
                s.DepartmentId,
                s.DepartmentName))
            .ToList();

        var permissions = current.Permissions.OrderBy(p => p, StringComparer.Ordinal).ToList();

        return new MeResponse(
            current.UserId,
            current.EmployeeId,
            current.Email,
            current.FullName,
            roles,
            permissions);
    }
}
