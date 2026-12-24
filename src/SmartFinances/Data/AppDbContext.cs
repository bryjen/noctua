using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SmartFinances.Models;
using SmartFinances.Models.Identity;
using SmartFinances.Models.Chat;
using SmartFinances.Models.Budget;
using SmartFinances.Models.Plaid;
using SmartFinances.Models.Transactions;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Services.Plaid.Infrastructure;

namespace SmartFinances.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Merchant> Merchants => Set<Merchant>();
    public DbSet<EnrichmentCache> EnrichmentCache => Set<EnrichmentCache>();
    public DbSet<RecurringTransaction> RecurringTransactions => Set<RecurringTransaction>();
    public override DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PlaidItem> PlaidItems => Set<PlaidItem>();
    public DbSet<PlaidAccount> PlaidAccounts => Set<PlaidAccount>();
    public DbSet<PlaidSyncRecord> PlaidSyncRecords => Set<PlaidSyncRecord>();
    public DbSet<DetachedPlaidItem> DetachedPlaidItems => Set<DetachedPlaidItem>();
    
    // Budgets
    public DbSet<TrackedBudget> TrackedBudgets => Set<TrackedBudget>();

    // AI Persistence
    public DbSet<ChatSession> Sessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    private void ConfigureTransactions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.PlaidTransactionId).HasMaxLength(64);
            entity.Property(e => e.Date).IsRequired();
            entity.Property(e => e.Description).IsRequired().HasMaxLength(512);
            entity.Property(e => e.PlaidAccountId).HasMaxLength(512);
            entity.Property(e => e.Category).HasMaxLength(128);
            entity.HasOne(e => e.Merchant).WithMany().HasForeignKey(e => e.MerchantId).OnDelete(DeleteBehavior.SetNull);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.DetailedCategory).HasMaxLength(128);
            entity.Property(e => e.RawPrimaryCategory).HasMaxLength(64);
            entity.Property(e => e.RawDetailedCategory).HasMaxLength(128);
            
            entity.Property(e => e.PaymentChannel).HasMaxLength(64);
            entity.Property(e => e.Currency).HasMaxLength(64);

            entity.ComplexProperty(e => e.Location, cp =>
            {
                cp.Property(l => l.Address).HasMaxLength(128);
                cp.Property(l => l.City).HasMaxLength(64);
                cp.Property(l => l.Region).HasMaxLength(64);
                cp.Property(l => l.PostalCode).HasMaxLength(32);
                cp.Property(l => l.Country).HasMaxLength(64);
                cp.Property(l => l.StoreNumber).HasMaxLength(64);

                cp.Property(l => l.Long);
                cp.Property(l => l.Lat);
            });

            // map `PersonalFinanceCategory` value object to existing columns
            entity.ComplexProperty(e => e.PlaidCategory, cp =>
            {
                cp.Property(c => c.Primary)
                    .HasColumnName("PlaidPrimaryCategory")
                    .HasConversion<string>()
                    .HasMaxLength(64)
                    .IsRequired();
                
                cp.Property(c => c.Detailed)
                    .HasColumnName("PlaidDetailedCategory")
                    .HasConversion<string>()
                    .HasMaxLength(128)
                    .IsRequired();
                
                cp.Property(c => c.Confidence)
                    .HasColumnName("ConfidenceLevel");
            });

            entity.HasIndex(e => e.Date);
            entity.HasIndex(e => e.PlaidTransactionId);
        });
    }

    private void ConfigureMerchants(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Merchant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlaidEntityId).HasMaxLength(256);
            
            entity.Property(e => e.Name).IsRequired().HasMaxLength(256);
            entity.Property(e => e.LogoUrl).HasMaxLength(512);
            entity.Property(e => e.Website).HasMaxLength(256);
            entity.Property(e => e.PfcPrimary).HasMaxLength(64);
            entity.Property(e => e.PfcDetailed).HasMaxLength(128);
            entity.Property(e => e.PhoneNumber).HasMaxLength(64);
            
            entity.HasIndex(e => e.PlaidEntityId).IsUnique();
        });
    }

    private void ConfigureEnrichmentCache(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EnrichmentCache>(entity =>
        {
            entity.HasKey(e => new { e.DescriptorKey, e.Vendor, e.Environment });

            entity.Property(e => e.DescriptorKey).IsRequired().HasMaxLength(128);
            entity.Property(e => e.Vendor).IsRequired().HasMaxLength(128);
            entity.Property(e => e.Environment)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();
            
            
            entity.Property(e => e.SampleDescription).HasMaxLength(512);
            entity.Property(e => e.NormalizerVersion).IsRequired();
            entity.Property(e => e.ResolvedAt).IsRequired();
            
            entity.HasOne(e => e.Merchant)
                .WithMany()
                .HasForeignKey(e => e.MerchantId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(required: false);
            
            // a resolved row must point at a merchant, an unresolved row must not
            // constraint ai generated
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_EnrichmentCache_Status_Merchant",
                "(\"Status\" = 'Resolved' AND \"MerchantId\" IS NOT NULL) OR (\"Status\" = 'Unresolved' AND \"MerchantId\" IS NULL)"));
            
            entity.HasIndex(e => e.MerchantId);
            entity.HasIndex(e => e.ExpiresAt);
        });
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        if (Database.IsNpgsql())
        {
            modelBuilder.HasDefaultSchema("noctua");
        }

        // Identity Tables - Moving to a dedicated schema
        modelBuilder.Entity<User>().ToTable("users", "noctua_auth");
        modelBuilder.Entity<IdentityRole<Guid>>().ToTable("roles", "noctua_auth");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles", "noctua_auth");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims", "noctua_auth");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins", "noctua_auth");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims", "noctua_auth");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens", "noctua_auth");
        
        
        ConfigureTransactions(modelBuilder);
        ConfigureMerchants(modelBuilder);
        ConfigureEnrichmentCache(modelBuilder);
        
        modelBuilder.Entity<RecurringTransaction>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Source).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(e => e.PlaidStreamId).HasMaxLength(256);
            entity.Property(e => e.PlaidAccountId).HasMaxLength(256);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(512);
            entity.Property(e => e.MerchantName).HasMaxLength(256);
            entity.Property(e => e.Frequency).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(e => e.UserNotes).HasMaxLength(1024);
            
            // Amount and currency properties
            entity.Property(e => e.AverageAmount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(e => e.AverageAmountCurrency).HasMaxLength(16);
            entity.Property(e => e.LastAmount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(e => e.LastAmountCurrency).HasMaxLength(16);

            entity.Property(rt => rt.Starred).HasDefaultValue(false);
            
            // Map PersonalFinanceCategory value object
            entity.ComplexProperty(e => e.Category, cp =>
            {
                cp.Property(c => c.Primary)
                    .HasColumnName("PlaidPrimaryCategory")
                    .HasConversion<string>()
                    .HasMaxLength(64);
                
                cp.Property(c => c.Detailed)
                    .HasColumnName("PlaidDetailedCategory")
                    .HasConversion<string>()
                    .HasMaxLength(128);
                
                cp.Property(c => c.Confidence)
                    .HasColumnName("CategoryConfidenceLevel");
            });
            
            // Indexes
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.PlaidStreamId);
            entity.HasIndex(e => new { e.UserId, e.IsActive });
            
            // Relationships
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.Provider).IsRequired();
            entity.Property(e => e.ProviderUserId).HasMaxLength(256);
            entity.Property(e => e.FirstName).HasMaxLength(128);
            entity.Property(e => e.LastName).HasMaxLength(128);
            entity.Property(e => e.PhoneCountryCode).HasMaxLength(5);
            entity.Property(e => e.Country).HasMaxLength(128);
            entity.Property(e => e.Address).HasMaxLength(256);
            entity.Property(e => e.City).HasMaxLength(128);
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.HasMany(e => e.RefreshTokens).WithOne(rt => rt.User).HasForeignKey(rt => rt.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(e => e.HasLinkedAccount).HasDefaultValue(false).IsRequired();
            entity.Property(e => e.HasSyncedTransactions).HasDefaultValue(false).IsRequired();
            entity.Property(e => e.OnboardingCompletedAt);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens", "noctua_auth");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).IsRequired().HasMaxLength(512);
            entity.Property(e => e.ReplacedByToken).HasMaxLength(512);
            entity.Property(e => e.RevocationReason).HasMaxLength(256);
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.UserId);
        });


        modelBuilder.Entity<PlaidItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlaidItemId).IsRequired().HasMaxLength(256);
            entity.Property(e => e.AccessToken).IsRequired().HasMaxLength(512);
            entity.Property(e => e.InstitutionName).HasMaxLength(256);
            entity.Property(e => e.Environment)
                .HasConversion(
                    v => v.ToString(),
                    v => Enum.Parse<PlaidEnvironment>(v))
                .HasMaxLength(256)
                .HasColumnType("text");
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
            entity.Property(e => e.Environment)
                .HasConversion(
                    v => v.ToString(),
                    v => Enum.Parse<PlaidEnvironment>(v))
                .HasMaxLength(256)
                .HasColumnType("text");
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
        modelBuilder.Entity<ChatSession>(entity =>
        {
            entity.ToTable("Sessions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(64);
            entity.Property(e => e.SerializedState).IsRequired();
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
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
