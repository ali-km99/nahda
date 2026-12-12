using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nahda.Domain.Entities;
using Nahda.Domain.Enums;
using Nahda.Infrastructure.Identity;

namespace Nahda.Infrastructure.Persistence;

public sealed class NahdaDbContext(DbContextOptions<NahdaDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<GuardianProfile> GuardianProfiles => Set<GuardianProfile>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<IdentityDocument> IdentityDocuments => Set<IdentityDocument>();
    public DbSet<ProfileReview> ProfileReviews => Set<ProfileReview>();
    public DbSet<CovenantVersion> CovenantVersions => Set<CovenantVersion>();
    public DbSet<CovenantAcceptance> CovenantAcceptances => Set<CovenantAcceptance>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<PaymentSettings> PaymentSettings => Set<PaymentSettings>();
    public DbSet<PaymentSubmission> PaymentSubmissions => Set<PaymentSubmission>();
    public DbSet<PaymentReview> PaymentReviews => Set<PaymentReview>();
    public DbSet<ContactRequest> ContactRequests => Set<ContactRequest>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AdminAction> AdminActions => Set<AdminAction>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigureIdentity(modelBuilder);
        ConfigureProfiles(modelBuilder);
        ConfigureReviewAndCovenant(modelBuilder);
        ConfigureSubscriptionsAndPayments(modelBuilder);
        ConfigureContactsAndOperations(modelBuilder);
    }

    private static void ConfigureIdentity(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<ApplicationUser>();
        user.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        user.Property(x => x.NormalizedPhoneNumber).HasMaxLength(20);
        user.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        user.Property(x => x.LastLoginIp).HasMaxLength(45);
        user.Property(x => x.LastUserAgent).HasMaxLength(500);
        user.HasIndex(x => x.NormalizedPhoneNumber).IsUnique().HasDatabaseName("UX_Users_NormalizedPhoneNumber");
        user.HasIndex(x => new { x.AccountType, x.AccountStatus });
        user.ToTable("AspNetUsers");
    }

    private static void ConfigureProfiles(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<City>(b =>
        {
            b.ToTable("Cities");
            b.HasKey(x => x.Id);
            b.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
            b.Property(x => x.NameEn).HasMaxLength(100);
            b.HasIndex(x => x.NameAr).IsUnique();
            b.HasIndex(x => new { x.IsActive, x.SortOrder });
        });

        modelBuilder.Entity<UserProfile>(b =>
        {
            b.ToTable("UserProfiles");
            b.HasKey(x => x.Id);
            b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            b.Property(x => x.Occupation).HasMaxLength(200);
            b.Property(x => x.HousingCity).HasMaxLength(100);
            b.Property(x => x.RejectionReason).HasMaxLength(1000);
            b.Property(x => x.DateOfBirth).HasColumnType("date");
            b.HasIndex(x => x.UserId).IsUnique();
            b.HasIndex(x => new { x.ProfileStatus, x.CityId });
            b.HasOne<ApplicationUser>().WithOne().HasForeignKey<UserProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.City).WithMany().HasForeignKey(x => x.CityId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
            b.ToTable(t => t.HasCheckConstraint("CK_UserProfiles_HousingTypeRequired", "[HasIndependentHousing] = 0 OR [HousingType] IS NOT NULL"));
        });

        modelBuilder.Entity<GuardianProfile>(b =>
        {
            b.ToTable("GuardianProfiles");
            b.HasKey(x => x.Id);
            b.Property(x => x.GuardianName).HasMaxLength(200).IsRequired();
            b.Property(x => x.RequiredQualifications).HasMaxLength(1000);
            b.Property(x => x.RejectionReason).HasMaxLength(1000);
            b.HasIndex(x => x.UserId).IsUnique();
            b.HasIndex(x => new { x.ProfileStatus, x.CityId });
            b.HasOne<ApplicationUser>().WithOne().HasForeignKey<GuardianProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.City).WithMany().HasForeignKey(x => x.CityId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
            b.ToTable(t => t.HasCheckConstraint("CK_GuardianProfiles_AgeRange", "[PreferredAgeMin] >= 18 AND [PreferredAgeMax] >= [PreferredAgeMin] AND [PreferredAgeMax] <= 100"));
        });
    }

    private static void ConfigureReviewAndCovenant(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IdentityDocument>(b =>
        {
            b.ToTable("IdentityDocuments");
            b.HasKey(x => x.Id);
            b.Property(x => x.FilePath).HasMaxLength(1000).IsRequired();
            b.Property(x => x.OriginalFileName).HasMaxLength(500).IsRequired();
            b.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            b.Property(x => x.RejectionReason).HasMaxLength(1000);
            b.HasIndex(x => x.UserId).IsUnique().HasFilter("[IsCurrent] = 1");
            b.HasIndex(x => new { x.Status, x.SubmittedAt });
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
            b.ToTable(t => t.HasCheckConstraint("CK_IdentityDocuments_SizeBytes", "[SizeBytes] > 0 AND [SizeBytes] <= 5242880"));
        });

        modelBuilder.Entity<ProfileReview>(b =>
        {
            b.ToTable("ProfileReviews");
            b.HasKey(x => x.Id);
            b.Property(x => x.Reason).HasMaxLength(1000);
            b.HasIndex(x => new { x.UserId, x.ReviewedAt });
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CovenantVersion>(b =>
        {
            b.ToTable("CovenantVersions");
            b.HasKey(x => x.Id);
            b.Property(x => x.VersionNumber).HasMaxLength(20).IsRequired();
            b.Property(x => x.TitleAr).HasMaxLength(200).IsRequired();
            b.Property(x => x.ContentAr).IsRequired();
            b.HasIndex(x => x.VersionNumber).IsUnique();
            b.HasIndex(x => x.IsActive).IsUnique().HasFilter("[IsActive] = 1");
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CovenantAcceptance>(b =>
        {
            b.ToTable("CovenantAcceptances");
            b.HasKey(x => x.Id);
            b.Property(x => x.IpAddress).HasMaxLength(45).IsRequired();
            b.Property(x => x.UserAgent).HasMaxLength(500);
            b.HasIndex(x => new { x.UserId, x.CovenantVersionId }).IsUnique();
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.CovenantVersion).WithMany().HasForeignKey(x => x.CovenantVersionId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureSubscriptionsAndPayments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SubscriptionPlan>(b =>
        {
            b.ToTable("SubscriptionPlans", t =>
            {
                t.HasCheckConstraint("CK_SubscriptionPlans_Price", "[PriceLYD] > 0");
                t.HasCheckConstraint("CK_SubscriptionPlans_Duration", "[DurationDays] > 0");
                t.HasCheckConstraint("CK_SubscriptionPlans_ContactLimit", "[MonthlyContactLimit] >= 0");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            b.Property(x => x.PriceLYD).HasPrecision(18, 2);
            b.HasIndex(x => new { x.IsActive, x.TargetAccountType, x.SortOrder });
        });

        modelBuilder.Entity<Subscription>(b =>
        {
            b.ToTable("Subscriptions", t =>
            {
                t.HasCheckConstraint("CK_Subscriptions_Price", "[PriceLYD] > 0");
                t.HasCheckConstraint("CK_Subscriptions_Duration", "[DurationDays] > 0");
                t.HasCheckConstraint("CK_Subscriptions_ContactLimit", "[MonthlyContactLimit] >= 0");
                t.HasCheckConstraint("CK_Subscriptions_DateRange", "[EndsAt] IS NULL OR [StartsAt] IS NULL OR [EndsAt] > [StartsAt]");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.PriceLYD).HasPrecision(18, 2);
            b.Property(x => x.CancellationReason).HasMaxLength(1000);
            b.HasIndex(x => new { x.UserId, x.Status });
            b.HasIndex(x => new { x.Status, x.EndsAt });
            b.Property<byte[]>("Version").IsRowVersion();
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentSettings>(b =>
        {
            b.ToTable("PaymentSettings", t => t.HasCheckConstraint("CK_PaymentSettings_Singleton", "[Id] = 1"));
            b.HasKey(x => x.Id);
            b.Property(x => x.PlatformBankName).HasMaxLength(200).IsRequired();
            b.Property(x => x.PlatformAccountNumber).HasMaxLength(100).IsRequired();
            b.Property(x => x.PlatformAccountName).HasMaxLength(200).IsRequired();
            b.Property(x => x.PlatformIban).HasMaxLength(100);
            b.Property(x => x.InstructionsAr).HasMaxLength(2000).IsRequired();
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentSubmission>(b =>
        {
            b.ToTable("PaymentSubmissions", t =>
            {
                t.HasCheckConstraint("CK_PaymentSubmissions_Amount", "[AmountLYD] > 0");
                t.HasCheckConstraint("CK_PaymentSubmissions_ReceiptSize", "[ReceiptSizeBytes] > 0 AND [ReceiptSizeBytes] <= 5242880");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.AmountLYD).HasPrecision(18, 2);
            b.Property(x => x.BankName).HasMaxLength(200).IsRequired();
            b.Property(x => x.SenderAccountNumber).HasMaxLength(100).IsRequired();
            b.Property(x => x.SenderAccountName).HasMaxLength(200).IsRequired();
            b.Property(x => x.TransactionReference).HasMaxLength(200);
            b.Property(x => x.ReceiptFilePath).HasMaxLength(1000).IsRequired();
            b.Property(x => x.ReceiptContentType).HasMaxLength(100).IsRequired();
            b.Property(x => x.IdempotencyKey).HasMaxLength(100).IsRequired();
            b.Property(x => x.RejectionReason).HasMaxLength(1000);
            b.HasIndex(x => x.IdempotencyKey).IsUnique();
            b.HasIndex(x => new { x.UserId, x.SubmittedAt });
            b.HasIndex(x => new { x.Status, x.SubmittedAt });
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<SubscriptionPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Subscription>().WithMany().HasForeignKey(x => x.SubscriptionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentReview>(b =>
        {
            b.ToTable("PaymentReviews");
            b.HasKey(x => x.Id);
            b.Property(x => x.Reason).HasMaxLength(1000);
            b.HasIndex(x => new { x.PaymentSubmissionId, x.ReviewedAt });
            b.HasOne<PaymentSubmission>().WithMany().HasForeignKey(x => x.PaymentSubmissionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureContactsAndOperations(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ContactRequest>(b =>
        {
            b.ToTable("ContactRequests", t => t.HasCheckConstraint("CK_ContactRequests_DifferentUsers", "[SenderUserId] <> [ReceiverUserId]"));
            b.HasKey(x => x.Id);
            b.Property(x => x.Message).HasMaxLength(500);
            b.Property(x => x.ResponseReason).HasMaxLength(1000);
            b.HasIndex(x => new { x.SenderUserId, x.ReceiverUserId }).IsUnique().HasFilter("[Status] = 1");
            b.HasIndex(x => new { x.SenderUserId, x.QuotaPeriodStart, x.SentAt });
            b.HasIndex(x => new { x.ReceiverUserId, x.Status, x.SentAt });
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReceiverUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(b =>
        {
            b.ToTable("Notifications");
            b.HasKey(x => x.Id);
            b.Property(x => x.TitleAr).HasMaxLength(200).IsRequired();
            b.Property(x => x.BodyAr).HasMaxLength(1000).IsRequired();
            b.Property(x => x.RelatedEntityType).HasMaxLength(100);
            b.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(b =>
        {
            b.ToTable("AuditLogs");
            b.HasKey(x => x.Id);
            b.Property(x => x.Action).HasMaxLength(100).IsRequired();
            b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            b.Property(x => x.EntityId).HasMaxLength(100);
            b.Property(x => x.IpAddress).HasMaxLength(45);
            b.Property(x => x.UserAgent).HasMaxLength(500);
            b.HasIndex(x => new { x.EntityType, x.EntityId });
            b.HasIndex(x => new { x.ActorUserId, x.CreatedAt });
            b.HasIndex(x => x.CreatedAt);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AdminAction>(b =>
        {
            b.ToTable("AdminActions");
            b.HasKey(x => x.Id);
            b.Property(x => x.Action).HasMaxLength(100).IsRequired();
            b.Property(x => x.TargetEntityType).HasMaxLength(100).IsRequired();
            b.Property(x => x.TargetEntityId).HasMaxLength(100);
            b.Property(x => x.Reason).HasMaxLength(1000);
            b.Property(x => x.IpAddress).HasMaxLength(45);
            b.HasIndex(x => new { x.AdminUserId, x.CreatedAt });
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AdminUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Report>(b =>
        {
            b.ToTable("Reports");
            b.HasKey(x => x.Id);
            b.Property(x => x.Details).HasMaxLength(2000);
            b.Property(x => x.AdminNote).HasMaxLength(1000);
            b.HasIndex(x => new { x.Status, x.CreatedAt });
            b.HasIndex(x => new { x.ReportedUserId, x.Status });
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReportedUserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ContactRequest>().WithMany().HasForeignKey(x => x.ReportedContactRequestId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RefreshToken>(b =>
        {
            b.ToTable("RefreshTokens");
            b.HasKey(x => x.Id);
            b.Property(x => x.TokenHash).HasMaxLength(500).IsRequired();
            b.Property(x => x.IpAddress).HasMaxLength(45);
            b.Property(x => x.UserAgent).HasMaxLength(500);
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.HasIndex(x => new { x.UserId, x.ExpiresAt });
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<RefreshToken>().WithMany().HasForeignKey(x => x.ReplacedByTokenId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PlatformSetting>(b =>
        {
            b.ToTable("PlatformSettings");
            b.HasKey(x => x.Key);
            b.Property(x => x.Key).HasMaxLength(100);
            b.Property(x => x.Value).HasMaxLength(1000).IsRequired();
            b.Property(x => x.DescriptionAr).HasMaxLength(500);
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
