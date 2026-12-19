using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LoggingApi.Dtos;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LoggingApi.Services;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "LoggingApi";
    public string Audience { get; set; } = "LoggingApi";
    public string Key { get; set; } = string.Empty;
    public int ExpiresMinutes { get; set; } = 60;
}

// სადემონსტრაციო მომხმარებლები appsettings.json-დან (რეალურ პროექტში ბაზიდან, ჰეშირებული პაროლით)
public class DemoUser
{
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public interface IAuthService
{
    LoginResponse? Login(LoginRequest request);
}

public class AuthService : IAuthService
{
    private readonly JwtOptions _jwt;
    private readonly List<DemoUser> _users;

    public AuthService(IOptions<JwtOptions> jwt, IConfiguration configuration)
    {
        _jwt = jwt.Value;
        _users = configuration.GetSection("DemoUsers").Get<List<DemoUser>>() ?? [];
    }

    public LoginResponse? Login(LoginRequest request)
    {
        var user = _users.FirstOrDefault(u =>
            string.Equals(u.UserName, request.UserName, StringComparison.OrdinalIgnoreCase) &&
            u.Password == request.Password);

        if (user is null)
            return null;

        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpiresMinutes);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserName),
            new Claim(ClaimTypes.Name, user.UserName)
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(_jwt.Issuer, _jwt.Audience, claims, expires: expires, signingCredentials: credentials);
        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), user.UserName, expires);
    }
}
