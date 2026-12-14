using FoodOrdering.LogsService.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.LogsService.Data;

public class LogsDbContext(DbContextOptions<LogsDbContext> options) : DbContext(options)
{
    public DbSet<Log> Logs => Set<Log>();
}