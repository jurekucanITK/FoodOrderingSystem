using FoodOrdering.ReviewsService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.ReviewsService.Data;

public class ReviewsDbContext(DbContextOptions<ReviewsDbContext> options) : DbContext(options)
{
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Review>()
            .HasIndex(r => new { r.UserId, r.DishId })
            .IsUnique();

        modelBuilder.Entity<Review>()
            .HasIndex(r => r.DishId);
    }
}
