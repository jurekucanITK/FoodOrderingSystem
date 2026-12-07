using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.UsersService.Dtos;

public record CreateUserDto
{
    [Required, MaxLength(50)]
    public string FirstName { get; init; } = "";

    [Required, MaxLength(50)]
    public string LastName { get; init; } = "";

    [Required, MaxLength(200), EmailAddress]
    public string Email { get; init; } = "";
    
    [Required, MinLength(8), MaxLength(100)]
    public string Password { get; init; } = "";

    [Required, MaxLength(20), Phone]
    public string PhoneNumber { get; init; } = "";

    [Required, MaxLength(200)]
    public string Address { get; init; } = "";

    [Required, MaxLength(100)]
    public string City { get; init; } = "";

    [Required, MaxLength(10)]
    public string PostalCode { get; init; } = "";
}
