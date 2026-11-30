using FoodOrdering.ReviewsService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.ReviewsService.Data;

public static class SeedData
{
    public static void Seed(DbContext context)
    {
        var reviews = context.Set<Review>();
        if (reviews.Any())
        {
            return;
        }

        reviews.AddRange(CreateReviews());
        context.SaveChanges();
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var reviews = context.Set<Review>();
        if (await reviews.AnyAsync(cancellationToken))
        {
            return;
        }

        reviews.AddRange(CreateReviews());
        await context.SaveChangesAsync(cancellationToken);
    }

    private static List<Review> CreateReviews() =>
    [
        new Review { UserId = 1, DishId = 1, Rating = 5, Comment = "Excellent, will order again." },
        new Review { UserId = 1, DishId = 2, Rating = 4, Comment = "Tasty, but a bit too salty." },
        new Review { UserId = 2, DishId = 1, Rating = 4, Comment = "Very good." },
        new Review { UserId = 2, DishId = 3, Rating = 3 },
        new Review { UserId = 3, DishId = 4, Rating = 5, Comment = "Best dessert in town." },
        new Review { UserId = 3, DishId = 5, Rating = 2, Comment = "Arrived cold." }
    ];
}
