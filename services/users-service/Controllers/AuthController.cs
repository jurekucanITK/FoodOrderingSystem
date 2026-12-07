using System.Text;
using FoodOrdering.UsersService.Data;
using FoodOrdering.UsersService.Dtos;
using FoodOrdering.UsersService.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FoodOrdering.UsersService.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(UsersDbContext db, IConfiguration configuration) : ControllerBase
{
    private static readonly PasswordHasher<User> PasswordHasher = new();

    [HttpPost("login")]
    [ProducesResponseType<LoginResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user is null
            || PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
        {
            return Problem(detail: "Invalid email or password", statusCode: StatusCodes.Status401Unauthorized);
        }

        return new LoginResponseDto(CreateToken(user));
    }

    private string CreateToken(User user)
    {
        var secret = configuration["JWT_SECRET"]!;
        var expiresMinutes = configuration.GetValue("JWT_EXPIRES_MINUTES", 60);
        var now = DateTime.UtcNow;

        var handler = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false };

        return handler.CreateToken(new SecurityTokenDescriptor
        {
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(),
                ["name"] = $"{user.FirstName} {user.LastName}"
            },
            IssuedAt = now,
            Expires = now.AddMinutes(expiresMinutes),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                SecurityAlgorithms.HmacSha256)
        });
    }
}
