namespace Nahda.Domain.Enums;

public enum AccountType { YoungMan = 1, Guardian = 2 }
public enum AccountStatus { Active = 1, Suspended = 2, Banned = 3 }
public enum PlanTargetAccountType { YoungMan = 1, Guardian = 2, Both = 3 }
public enum ProfileStatus { Incomplete = 1, PendingReview = 2, Approved = 3, Rejected = 4, Hidden = 5 }
public enum IdentityStatus { NotSubmitted = 1, Pending = 2, Approved = 3, Rejected = 4, RequiresResubmission = 5 }
public enum IdentityDocumentType { NationalId = 1, Passport = 2, Other = 3 }
public enum ProfileType { YoungMan = 1, Guardian = 2 }
public enum ProfileReviewDecision { Approved = 1, Rejected = 2, Hidden = 3, Unhidden = 4 }
public enum SubscriptionStatus { PendingPayment = 1, PendingReview = 2, Active = 3, Expired = 4, Rejected = 5, Cancelled = 6 }
public enum PaymentStatus { PendingReview = 1, Approved = 2, Rejected = 3, RequiresCorrection = 4 }
public enum PaymentReviewDecision { Approved = 1, Rejected = 2, RequiresCorrection = 3 }
public enum ContactRequestStatus { Pending = 1, Accepted = 2, Rejected = 3, Withdrawn = 4 }
public enum EducationLevel { None = 1, Primary = 2, Secondary = 3, Diploma = 4, Bachelor = 5, Master = 6, PhD = 7 }
public enum MaritalStatus { Single = 1, Divorced = 2, Widowed = 3 }
public enum HousingType { Owned = 1, Rented = 2 }
public enum RelationshipToWard { Father = 1, Brother = 2, Uncle = 3, Grandfather = 4, Other = 5 }
public enum ReportReason { InappropriateContent = 1, FakeProfile = 2, Harassment = 3, Other = 4 }
public enum ReportStatus { Pending = 1, Reviewed = 2, ActionTaken = 3, Dismissed = 4 }
public enum NotificationType { IdentityApproved = 1, IdentityRejected, ProfileApproved, ProfileRejected, PaymentApproved, PaymentRejected, PaymentRequiresCorrection, SubscriptionActivated, SubscriptionExpired, ContactReceived, ContactAccepted, ContactRejected, AccountSuspended, ReportReviewed, CovenantUpdated }
