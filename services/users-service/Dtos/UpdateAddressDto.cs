using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.UsersService.Dtos;

public record UpdateAddressDto
{
    [Required, MaxLength(200)]
    public string Address { get; init; } = "";

    [Required, MaxLength(100)]
    public string City { get; init; } = "";

    [Required, MaxLength(10)]
    public string PostalCode { get; init; } = "";
}
