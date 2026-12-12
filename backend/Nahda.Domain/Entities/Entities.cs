using Nahda.Domain.Enums;

namespace Nahda.Domain.Entities;

public sealed class UserProfile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public int CityId { get; set; }
    public EducationLevel EducationLevel { get; set; }
    public string? Occupation { get; set; }
    public MaritalStatus MaritalStatus { get; set; }
    public bool HasIndependentHousing { get; set; }
    public HousingType? HousingType { get; set; }
    public string? HousingCity { get; set; }
    public ProfileStatus ProfileStatus { get; set; } = ProfileStatus.Incomplete;
    public bool IsHidden { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public City City { get; set; } = null!;
}

public sealed class GuardianProfile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string GuardianName { get; set; } = string.Empty;
    public int CityId { get; set; }
    public RelationshipToWard RelationshipToWard { get; set; }
    public int PreferredAgeMin { get; set; }
    public int PreferredAgeMax { get; set; }
    public string? RequiredQualifications { get; set; }
    public EducationLevel? PreferredEducationLevel { get; set; }
    public ProfileStatus ProfileStatus { get; set; } = ProfileStatus.Incomplete;
    public bool IsHidden { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public City City { get; set; } = null!;
}

public sealed class City
{
    public int Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class IdentityDocument
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public IdentityDocumentType DocumentType { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public IdentityStatus Status { get; set; } = IdentityStatus.Pending;
    public bool IsCurrent { get; set; } = true;
    public string? RejectionReason { get; set; }
    public DateTime SubmittedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class ProfileReview
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public ProfileType ProfileType { get; set; }
    public ProfileStatus PreviousStatus { get; set; }
    public ProfileStatus NewStatus { get; set; }
    public ProfileReviewDecision Decision { get; set; }
    public string? Reason { get; set; }
    public Guid ReviewedByUserId { get; set; }
    public DateTime ReviewedAt { get; set; }
}

public sealed class CovenantVersion
{
    public Guid Id { get; set; }
    public string VersionNumber { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string ContentAr { get; set; } = string.Empty;
    public DateTime EffectiveFrom { get; set; }
    public bool IsActive { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class CovenantAcceptance
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid CovenantVersionId { get; set; }
    public DateTime AcceptedAt { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string? UserAgent { get; set; }
    public CovenantVersion CovenantVersion { get; set; } = null!;
}

public sealed class SubscriptionPlan
{
    public Guid Id { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public PlanTargetAccountType TargetAccountType { get; set; }
    public decimal PriceLYD { get; set; }
    public int DurationDays { get; set; }
    public int MonthlyContactLimit { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class Subscription
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.PendingPayment;
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public decimal PriceLYD { get; set; }
    public int DurationDays { get; set; }
    public int MonthlyContactLimit { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public SubscriptionPlan Plan { get; set; } = null!;
}

public sealed class PaymentSettings
{
    public int Id { get; set; } = 1;
    public string PlatformBankName { get; set; } = string.Empty;
    public string PlatformAccountNumber { get; set; } = string.Empty;
    public string PlatformAccountName { get; set; } = string.Empty;
    public string? PlatformIban { get; set; }
    public string InstructionsAr { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid UpdatedByUserId { get; set; }
}

public sealed class PaymentSubmission
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public Guid SubscriptionId { get; set; }
    public decimal AmountLYD { get; set; }
    public string BankName { get; set; } = string.Empty;
    public string SenderAccountNumber { get; set; } = string.Empty;
    public string SenderAccountName { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public string ReceiptFilePath { get; set; } = string.Empty;
    public string ReceiptContentType { get; set; } = string.Empty;
    public long ReceiptSizeBytes { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.PendingReview;
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class PaymentReview
{
    public Guid Id { get; set; }
    public Guid PaymentSubmissionId { get; set; }
    public PaymentReviewDecision Decision { get; set; }
    public string? Reason { get; set; }
    public Guid ReviewedByUserId { get; set; }
    public DateTime ReviewedAt { get; set; }
}

public sealed class ContactRequest
{
    public Guid Id { get; set; }
    public Guid SenderUserId { get; set; }
    public Guid ReceiverUserId { get; set; }
    public ContactRequestStatus Status { get; set; } = ContactRequestStatus.Pending;
    public string? Message { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string? ResponseReason { get; set; }
    public DateTime QuotaPeriodStart { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public NotificationType Type { get; set; }
    public string TitleAr { get; set; } = string.Empty;
    public string BodyAr { get; set; } = string.Empty;
    public string? RelatedEntityType { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class AuditLog
{
    public long Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class AdminAction
{
    public Guid Id { get; set; }
    public Guid AdminUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string TargetEntityType { get; set; } = string.Empty;
    public string? TargetEntityId { get; set; }
    public string? BeforeSnapshot { get; set; }
    public string? AfterSnapshot { get; set; }
    public string? Reason { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class Report
{
    public Guid Id { get; set; }
    public Guid ReporterUserId { get; set; }
    public Guid ReportedUserId { get; set; }
    public Guid? ReportedProfileId { get; set; }
    public Guid? ReportedContactRequestId { get; set; }
    public ReportReason Reason { get; set; }
    public string? Details { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Pending;
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? AdminNote { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedByTokenId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class PlatformSetting
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? DescriptionAr { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid UpdatedByUserId { get; set; }
}
