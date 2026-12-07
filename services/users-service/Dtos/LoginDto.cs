using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.UsersService.Dtos;

public record LoginDto
{
    [Required, EmailAddress]
    public string Email { get; init; } = "";

    [Required]
    public string Password { get; init; } = "";
}
