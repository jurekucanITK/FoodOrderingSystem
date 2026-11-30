using FoodOrdering.OrdersService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.OrdersService.Data;

public static class SeedData
{
    public static void Seed(DbContext context)
    {
        var orders = context.Set<Order>();
        if (orders.Any())
        {
            return;
        }

        orders.AddRange(CreateOrders());
        context.SaveChanges();
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var orders = context.Set<Order>();
        if (await orders.AnyAsync(cancellationToken))
        {
            return;
        }

        orders.AddRange(CreateOrders());
        await context.SaveChangesAsync(cancellationToken);
    }

    private static List<Order> CreateOrders() =>
    [
        new Order
        {
            UserId = 1,
            CreatedAt = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc),
            Status = "Confirmed",
            TotalPrice = 24.50m,
            Items =
            [
                new OrderItem { DishId = 1, DishName = "Margherita Pizza", Quantity = 2, PriceAtOrder = 9.50m },
                new OrderItem { DishId = 2, DishName = "Caesar Salad", Quantity = 1, PriceAtOrder = 5.50m }
            ]
        },
        new Order
        {
            UserId = 2,
            CreatedAt = new DateTime(2026, 1, 11, 18, 30, 0, DateTimeKind.Utc),
            Status = "Pending",
            TotalPrice = 11.00m,
            Items =
            [
                new OrderItem { DishId = 3, DishName = "Beef Burger", Quantity = 1, PriceAtOrder = 11.00m }
            ]
        }
    ];
}
