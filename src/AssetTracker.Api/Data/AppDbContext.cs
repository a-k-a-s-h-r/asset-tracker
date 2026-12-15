using AssetTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AssetTracker.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Asset> Assets => Set<Asset>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Asset>(entity =>
        {
            entity.ToTable("assets");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.AssetCode).HasColumnName("asset_code").HasMaxLength(20).IsRequired();
            entity.Property(a => a.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(a => a.Category).HasColumnName("category").HasConversion<string>().HasMaxLength(20);
            entity.Property(a => a.Location).HasColumnName("location").HasConversion<string>().HasMaxLength(20);
            entity.Property(a => a.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            entity.Property(a => a.CreatedAt).HasColumnName("created_at");
            entity.Property(a => a.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(a => a.AssetCode).IsUnique();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.AssetId).HasColumnName("asset_id");
            entity.Property(l => l.Action).HasColumnName("action").HasConversion<string>().HasMaxLength(20);
            entity.Property(l => l.ChangedBy).HasColumnName("changed_by").HasMaxLength(100).IsRequired();
            entity.Property(l => l.Changes).HasColumnName("changes").IsRequired();
            entity.Property(l => l.Timestamp).HasColumnName("timestamp");
            entity.HasOne(l => l.Asset)
                  .WithMany(a => a.AuditLogs)
                  .HasForeignKey(l => l.AssetId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter()
            : base(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
        {
        }
    }
}
