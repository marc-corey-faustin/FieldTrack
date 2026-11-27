using FieldTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FieldTrack.Api.Data;

public class FieldTrackDbContext(DbContextOptions<FieldTrackDbContext> options) : DbContext(options)
{
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var workOrder = modelBuilder.Entity<WorkOrder>();
        workOrder.Property(w => w.Title).HasMaxLength(200);
        workOrder.Property(w => w.Description).HasMaxLength(2000);
        workOrder.Property(w => w.Address).HasMaxLength(300);
        workOrder.Property(w => w.AssignedTo).HasMaxLength(100);
        // Save the status as text ("Open") so the database is easy to read.
        workOrder.Property(w => w.Status).HasConversion<string>().HasMaxLength(20);
        workOrder.HasIndex(w => w.Status);
        // SQLite doesn't store time zones, so mark times as UTC again when reading them back.
        workOrder.Property(w => w.CreatedAt)
            .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        workOrder.Property(w => w.CompletedAt)
            .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
    }
}
