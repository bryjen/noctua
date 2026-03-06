using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Models;

namespace SmartFinances.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<TransactionEnrichment> TransactionEnrichments => Set<TransactionEnrichment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Filter).HasMaxLength(64);
            entity.Property(e => e.Date).IsRequired();
            entity.Property(e => e.Description).IsRequired().HasMaxLength(512);
            entity.Property(e => e.SubDescription).HasMaxLength(512);
            entity.Property(e => e.Merchant).HasMaxLength(256);
            entity.Property(e => e.Category).HasMaxLength(128);
            entity.Property(e => e.PlaidPrimaryCategory).HasConversion<string>().HasMaxLength(64).IsRequired();
            entity.Property(e => e.Type).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Balance).HasColumnType("decimal(18,2)");
            entity.Property(e => e.DetailedCategory).HasMaxLength(128);
            entity.Property(e => e.PlaidDetailedCategory).HasConversion<string>().HasMaxLength(128).IsRequired();
            entity.Property(e => e.RawPrimaryCategory).HasMaxLength(64);
            entity.Property(e => e.RawDetailedCategory).HasMaxLength(128);

            entity.HasIndex(e => e.Date);
        });

        modelBuilder.Entity<TransactionEnrichment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TransactionId).IsUnique();
        });
    }
}
