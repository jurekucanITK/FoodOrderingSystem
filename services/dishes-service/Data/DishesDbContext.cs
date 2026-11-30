using FoodOrdering.DishesService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.DishesService.Data;

public class DishesDbContext(DbContextOptions<DishesDbContext> options) : DbContext(options)
{
    public DbSet<Dish> Dishes => Set<Dish>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Dish>()
            .HasIndex(d => d.CategoryId);
    }
}
