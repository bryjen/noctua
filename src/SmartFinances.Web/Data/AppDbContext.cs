using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Imports;

namespace SmartFinances.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<TransactionImportBatch> TransactionImportBatches => Set<TransactionImportBatch>();
    public DbSet<TransactionImportRow> TransactionImportRows => Set<TransactionImportRow>();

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
            entity.Property(e => e.Type).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Balance).HasColumnType("decimal(18,2)");

            entity.HasIndex(e => e.Date);
        });

        modelBuilder.Entity<TransactionImportBatch>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Provider).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(e => e.ErrorMessage).HasMaxLength(1024);

            entity.HasIndex(e => e.StartedAtUtc);
            entity.HasIndex(e => new { e.Status, e.StartedAtUtc });

            entity.HasMany(e => e.Rows)
                .WithOne(e => e.Batch)
                .HasForeignKey(e => e.BatchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TransactionImportRow>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Outcome).HasConversion<string>().HasMaxLength(24);
            entity.Property(e => e.Message).HasMaxLength(512);
            entity.Property(e => e.RawDate).HasMaxLength(64);
            entity.Property(e => e.RawDescription).HasMaxLength(512);
            entity.Property(e => e.RawSubDescription).HasMaxLength(512);
            entity.Property(e => e.RawType).HasMaxLength(64);
            entity.Property(e => e.RawAmount).HasMaxLength(64);
            entity.Property(e => e.RawBalance).HasMaxLength(64);

            entity.HasIndex(e => e.BatchId);
            entity.HasIndex(e => e.Outcome);

            entity.HasOne(e => e.InsertedTransaction)
                .WithMany()
                .HasForeignKey(e => e.InsertedTransactionId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
