namespace FoodOrdering.UsersService.Dtos;

public record UserDto(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string Address,
    string City,
    string PostalCode,
    DateTime CreatedAt);
