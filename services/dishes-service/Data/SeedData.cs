using FoodOrdering.DishesService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.DishesService.Data;

public static class SeedData
{
    public static void Seed(DbContext context)
    {
        var dishes = context.Set<Dish>();
        if (dishes.Any())
        {
            return;
        }

        dishes.AddRange(CreateDishes());
        context.SaveChanges();
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var dishes = context.Set<Dish>();
        if (await dishes.AnyAsync(cancellationToken))
        {
            return;
        }

        dishes.AddRange(CreateDishes());
        await context.SaveChangesAsync(cancellationToken);
    }

    // Vrstni red je pomemben: v prazni tabeli dobijo ID-je 1-5, na katere računajo druge storitve.
    // CategoryId 1-4 so začetne kategorije iz categories-service.
    private static List<Dish> CreateDishes() =>
    [
        new Dish { Name = "Bruschetta", Description = "Toasted bread with tomatoes, garlic and basil", Price = 5.90m, CategoryId = 1 },
        new Dish { Name = "Beef Burger", Description = "Beef patty with cheese, salad and fries", Price = 12.50m, CategoryId = 2 },
        new Dish { Name = "Margherita Pizza", Description = "Tomato sauce, mozzarella and basil", Price = 9.80m, CategoryId = 2 },
        new Dish { Name = "Chocolate Cake", Description = "Rich chocolate cake with cream", Price = 4.50m, CategoryId = 3 },
        new Dish { Name = "Lemonade", Description = "Homemade lemonade with mint", Price = 3.20m, CategoryId = 4 }
    ];
}
