using LoggingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace LoggingApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ActionLog> ActionLogs => Set<ActionLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ხშირად ვეძებთ მომხმარებლით და დროით
        modelBuilder.Entity<ActionLog>().HasIndex(a => a.UserId);
        modelBuilder.Entity<ActionLog>().HasIndex(a => a.Timestamp);
    }
}
