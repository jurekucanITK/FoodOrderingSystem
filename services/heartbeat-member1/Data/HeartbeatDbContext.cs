using FoodOrdering.HeartbeatService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.HeartbeatService.Data;

public class HeartbeatDbContext(DbContextOptions<HeartbeatDbContext> options) : DbContext(options)
{
    public DbSet<Heartbeat> Heartbeats => Set<Heartbeat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Heartbeat>()
            .HasIndex(h => new { h.ServiceName, h.ReceivedAt });
    }
}
