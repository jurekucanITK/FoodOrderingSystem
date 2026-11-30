using FoodOrdering.CategoriesService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.CategoriesService.Data;

public static class SeedData
{
    public static void Seed(DbContext context)
    {
        var categories = context.Set<Category>();
        if (categories.Any())
        {
            return;
        }

        categories.AddRange(CreateCategories());
        context.SaveChanges();
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var categories = context.Set<Category>();
        if (await categories.AnyAsync(cancellationToken))
        {
            return;
        }

        categories.AddRange(CreateCategories());
        await context.SaveChangesAsync(cancellationToken);
    }

    // Vrstni red je pomemben: v prazni tabeli dobijo ID-je 1-4, na katere računa dishes-service.
    private static List<Category> CreateCategories() =>
    [
        new Category { Name = "Appetizers", Description = "Small dishes served before the main course" },
        new Category { Name = "Main Courses", Description = "Hearty main dishes" },
        new Category { Name = "Desserts", Description = "Sweet dishes served after the meal" },
        new Category { Name = "Drinks", Description = "Cold and hot beverages" }
    ];
}
