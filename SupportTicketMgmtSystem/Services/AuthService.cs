using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SupportTicketMgmtSystem.Data;
using SupportTicketMgmtSystem.DTOs;
using SupportTicketMgmtSystem.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SupportTicketMgmtSystem.Services;

public interface IAuthService
{
    Task<(bool Success, string Message, AuthResponseDto? Data)> Register(RegisterDto dto);
    Task<AuthResponseDto?> Login(LoginDto dto);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly string _jwtKey;

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _jwtKey = config["JwtKey"]!;
    }

    public async Task<(bool Success, string Message, AuthResponseDto? Data)> Register(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLower();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return (false, "Email already exists.", null);

        var user = new User
        {
            Name = dto.Name.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = UserRole.User
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return (true, "Registered", MakeResponse(user));
    }

    public async Task<AuthResponseDto?> Login(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return null;

        return MakeResponse(user);
    }

    private AuthResponseDto MakeResponse(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds
        );

        return new AuthResponseDto(
            new JwtSecurityTokenHandler().WriteToken(token),
            user.Name,
            user.Role.ToString()
        );
    }
}
