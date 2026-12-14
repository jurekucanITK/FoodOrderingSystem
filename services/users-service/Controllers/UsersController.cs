using System.Security.Claims;
using FoodOrdering.UsersService.Clients;
using FoodOrdering.UsersService.Data;
using FoodOrdering.UsersService.Dtos;
using FoodOrdering.UsersService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.UsersService.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController(UsersDbContext db, CartClient cartClient) : ControllerBase
{
    private const int MaxBulkSize = 50;

    private static readonly PasswordHasher<User> PasswordHasher = new();

    [HttpGet]
    [ProducesResponseType<List<UserDto>>(StatusCodes.Status200OK)]
    public async Task<List<UserDto>> GetAll()
    {
        return await db.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => ToDto(u))
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetById(int id)
    {
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => ToDto(u))
            .FirstOrDefaultAsync();

        if (user is null)
        {
            return Problem(detail: $"User {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return user;
    }

    [HttpGet("by-email")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetByEmail([FromQuery] string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Email == normalizedEmail)
            .Select(u => ToDto(u))
            .FirstOrDefaultAsync();

        if (user is null)
        {
            return Problem(detail: $"User with email {normalizedEmail} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return user;
    }

    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create(CreateUserDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            return Problem(detail: $"Email {email} is already in use", statusCode: StatusCodes.Status409Conflict);
        }

        var user = new User
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = email,
            PhoneNumber = dto.PhoneNumber,
            Address = dto.Address,
            City = dto.City,
            PostalCode = dto.PostalCode
        };
        user.PasswordHash = PasswordHasher.HashPassword(user, dto.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = user.Id }, ToDto(user));
    }

    [HttpPost("bulk")]
    [ProducesResponseType<List<UserDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<List<UserDto>>> CreateBulk(List<CreateUserDto> dtos)
    {
        if (dtos.Count == 0 || dtos.Count > MaxBulkSize)
        {
            return Problem(detail: $"Request must contain between 1 and {MaxBulkSize} users", statusCode: StatusCodes.Status400BadRequest);
        }

        var emails = dtos.Select(d => NormalizeEmail(d.Email)).ToList();

        var duplicateInRequest = emails.GroupBy(e => e).FirstOrDefault(g => g.Count() > 1);
        if (duplicateInRequest is not null)
        {
            return Problem(detail: $"Email {duplicateInRequest.Key} appears more than once in the request", statusCode: StatusCodes.Status409Conflict);
        }

        var existingEmails = await db.Users
            .Where(u => emails.Contains(u.Email))
            .Select(u => u.Email)
            .ToListAsync();
        if (existingEmails.Count > 0)
        {
            return Problem(detail: $"Emails already in use: {string.Join(", ", existingEmails)}", statusCode: StatusCodes.Status409Conflict);
        }

        var users = new List<User>();
        foreach (var d in dtos)
        {
            var user = new User
            {
                FirstName = d.FirstName,
                LastName = d.LastName,
                Email = NormalizeEmail(d.Email),
                PhoneNumber = d.PhoneNumber,
                Address = d.Address,
                City = d.City,
                PostalCode = d.PostalCode
            };
            user.PasswordHash = PasswordHasher.HashPassword(user, d.Password);
            users.Add(user);
        }

        db.Users.AddRange(users);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, users.Select(ToDto).ToList());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Update(int id, UpdateUserDto dto)
    {
        if (id != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return Problem(detail: $"User {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        var email = NormalizeEmail(dto.Email);
        if (await db.Users.AnyAsync(u => u.Email == email && u.Id != id))
        {
            return Problem(detail: $"Email {email} is already in use", statusCode: StatusCodes.Status409Conflict);
        }

        user.FirstName = dto.FirstName;
        user.LastName = dto.LastName;
        user.Email = email;
        user.PhoneNumber = dto.PhoneNumber;
        user.Address = dto.Address;
        user.City = dto.City;
        user.PostalCode = dto.PostalCode;
        await db.SaveChangesAsync();

        return ToDto(user);
    }

    [HttpPut("{id:int}/address")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> UpdateAddress(int id, UpdateAddressDto dto)
    {
        if (id != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return Problem(detail: $"User {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        user.Address = dto.Address;
        user.City = dto.City;
        user.PostalCode = dto.PostalCode;
        await db.SaveChangesAsync();

        return ToDto(user);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Delete(int id)
    {
        if (id != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return Problem(detail: $"User {id} not found", statusCode: StatusCodes.Status404NotFound);
        }

        if (!await cartClient.ClearCartAsync(user.Id, Request.Headers.Authorization.ToString(), Request.Headers["X-Correlation-Id"].ToString()))
        {
            return Problem(detail: "Cart service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        db.Users.Remove(user);
        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("by-email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> DeleteByEmail([FromQuery] string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);
        if (user is null)
        {
            return Problem(detail: $"User with email {normalizedEmail} not found", statusCode: StatusCodes.Status404NotFound);
        }

        if (user.Id != CurrentUserId())
        {
            return Problem(detail: "You can only modify your own data", statusCode: StatusCodes.Status403Forbidden);
        }

        if (!await cartClient.ClearCartAsync(user.Id, Request.Headers.Authorization.ToString(), Request.Headers["X-Correlation-Id"].ToString()))
        {
            return Problem(detail: "Cart service is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        db.Users.Remove(user);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private int CurrentUserId() => int.Parse(User.FindFirstValue("sub")!);

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static UserDto ToDto(User u) => new(
        u.Id, u.FirstName, u.LastName, u.Email, u.PhoneNumber,
        u.Address, u.City, u.PostalCode, u.CreatedAt);
}
