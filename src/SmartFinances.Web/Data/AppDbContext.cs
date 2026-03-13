using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Models.User;
using SmartFinances.Web.Models.EfCore;
using SmartFinances.Web.Models.EfCore.Ai;

namespace SmartFinances.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<TransactionEnrichment> TransactionEnrichments => Set<TransactionEnrichment>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetRequest> PasswordResetRequests => Set<PasswordResetRequest>();
    public DbSet<PlaidItem> PlaidItems => Set<PlaidItem>();
    public DbSet<PlaidAccount> PlaidAccounts => Set<PlaidAccount>();
    public DbSet<PlaidSyncRecord> PlaidSyncRecords => Set<PlaidSyncRecord>();
    public DbSet<DetachedPlaidItem> DetachedPlaidItems => Set<DetachedPlaidItem>();
    
    // Budgets
    public DbSet<TrackedBudget> TrackedBudgets => Set<TrackedBudget>();

    // AI Persistence
    public DbSet<SessionEntity> Sessions => Set<SessionEntity>();
    public DbSet<ChatMessageEntity> ChatMessages => Set<ChatMessageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        if (Database.IsNpgsql())
            modelBuilder.HasDefaultSchema("noctua");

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
            entity.HasIndex(e => e.Filter);
        });

        modelBuilder.Entity<TransactionEnrichment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TransactionId).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Provider).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(256);
            entity.Property(e => e.ProviderUserId).HasMaxLength(256);
            entity.Property(e => e.FirstName).HasMaxLength(128);
            entity.Property(e => e.LastName).HasMaxLength(128);
            entity.Property(e => e.Username).HasMaxLength(128);
            entity.Property(e => e.PhoneCountryCode).HasMaxLength(5);
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);
            entity.Property(e => e.Country).HasMaxLength(128);
            entity.Property(e => e.Address).HasMaxLength(256);
            entity.Property(e => e.City).HasMaxLength(128);
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasMany(e => e.RefreshTokens).WithOne(rt => rt.User).HasForeignKey(rt => rt.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.PasswordResetRequests).WithOne(pr => pr.User).HasForeignKey(pr => pr.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(e => e.HasLinkedAccount).HasDefaultValue(false).IsRequired();
            entity.Property(e => e.HasSyncedTransactions).HasDefaultValue(false).IsRequired();
            entity.Property(e => e.OnboardingCompletedAt);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).IsRequired().HasMaxLength(512);
            entity.Property(e => e.ReplacedByToken).HasMaxLength(512);
            entity.Property(e => e.RevocationReason).HasMaxLength(256);
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<PasswordResetRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).IsRequired().HasMaxLength(512);
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<PlaidItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlaidItemId).IsRequired().HasMaxLength(256);
            entity.Property(e => e.AccessToken).IsRequired().HasMaxLength(512);
            entity.Property(e => e.InstitutionName).HasMaxLength(256);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.PlaidItemId).IsUnique();
            entity.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlaidAccount>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlaidAccountId).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(64);
            entity.HasIndex(e => e.PlaidAccountId);
            entity.HasOne<PlaidItem>().WithMany().HasForeignKey(e => e.PlaidItemFk).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlaidSyncRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlaidItemId).IsRequired().HasMaxLength(256);
            entity.Property(e => e.SyncedAt)
                .HasConversion(
                    v => v.Ticks,
                    v => new DateTimeOffset(v, TimeSpan.Zero));
            entity.HasIndex(e => e.PlaidItemFk);
            entity.HasIndex(e => e.PlaidItemId);
            entity.HasOne(e => e.PlaidItem).WithMany().HasForeignKey(e => e.PlaidItemFk).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DetachedPlaidItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlaidItemId).IsRequired().HasMaxLength(256);
            entity.Property(e => e.AccessToken).IsRequired().HasMaxLength(512);
            entity.Property(e => e.InstitutionName).HasMaxLength(256);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.PlaidItemId).IsUnique();
        });

        // TrackedBudget
        modelBuilder.Entity<TrackedBudget>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(128);
            entity.Property(e => e.LimitAmount).HasColumnType("decimal(18,2)");
            entity.HasIndex(e => new { e.UserId, e.Month, e.Year });
        });

        // AI Persistence Mappings
        modelBuilder.Entity<SessionEntity>(entity =>
        {
            entity.ToTable("Sessions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(64);
            entity.Property(e => e.SerializedState).IsRequired();
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<ChatMessageEntity>(entity =>
        {
            entity.ToTable("ChatMessages");
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(256);
            entity.Property(e => e.SessionId).HasMaxLength(256);
            entity.HasIndex(e => e.SessionId);
        });

        // Npgsql requires DateTime values to have an explicit Kind. Treat all
        // DateTime/DateTime? properties with Kind=Unspecified as UTC.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : v,
            v => v);
        var utcConverterNullable = new ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue && v.Value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v,
            v => v);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        foreach (var property in entityType.GetProperties())
        {
            if (property.ClrType == typeof(DateTime))
                property.SetValueConverter(utcConverter);
            else if (property.ClrType == typeof(DateTime?))
                property.SetValueConverter(utcConverterNullable);
        }
    }
}
