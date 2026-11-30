using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.OrdersService.Dtos;

public record UpdateOrderStatusDto(
    [Required, RegularExpression("^(Pending|Confirmed|Completed|Cancelled)$", ErrorMessage = "Status must be Pending, Confirmed, Completed, or Cancelled.")]
    string Status);
