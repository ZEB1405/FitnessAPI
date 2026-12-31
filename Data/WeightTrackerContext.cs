using FitnessApi.Models;
using Microsoft.EntityFrameworkCore;

namespace FitnessApi.Data;

public class WeightTrackerContext : DbContext
{
    public WeightTrackerContext(DbContextOptions<WeightTrackerContext> options) : base(options)
    {
        
    }
    public DbSet<WeightEntry> WeightEntries { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite does not store DateTime.Kind, so mark values as UTC when they are read back.
        modelBuilder.Entity<WeightEntry>()
            .Property(w => w.RecordedAt)
            .HasConversion(
                value => value,
                value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
    }
}