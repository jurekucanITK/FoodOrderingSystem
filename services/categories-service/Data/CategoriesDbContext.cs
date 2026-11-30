using FoodOrdering.CategoriesService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.CategoriesService.Data;

public class CategoriesDbContext(DbContextOptions<CategoriesDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>()
            .HasIndex(c => c.Name)
            .IsUnique();
    }
}
