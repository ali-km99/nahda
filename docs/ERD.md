# مخطط العلاقات — ERD

> **الحالة:** المرحلة 0 — مسودة للمراجعة والاعتماد
> **التاريخ:** 2026-12-11
> **ملاحظة:** هذا المستند مكمل لـ `DATABASE-DESIGN.md` — عند أي تعارض، يرجع لـ DATABASE-DESIGN.

---

## 1. ERD بصيغة Mermaid

```mermaid
erDiagram
    Cities ||--o{ UserProfiles : "has"
    Cities ||--o{ GuardianProfiles : "has"

    Users ||--o| UserProfiles : "owns (YoungMan)"
    Users ||--o| GuardianProfiles : "owns (Guardian)"

    Users ||--o{ IdentityDocuments : "submits"
    Users ||--o{ ProfileReviews : "has"
    Users ||--o{ CovenantAcceptances : "accepts"
    CovenantVersions ||--o{ CovenantAcceptances : "accepted"

    Users ||--o{ Subscriptions : "has"
    SubscriptionPlans ||--o{ Subscriptions : "defines"
    Users ||--o{ PaymentSubmissions : "submits"
    SubscriptionPlans ||--o{ PaymentSubmissions : "for"
    Subscriptions ||--o{ PaymentSubmissions : "activated by"
    PaymentSubmissions ||--o{ PaymentReviews : "reviewed"

    Users ||--o{ ContactRequests : "sends"
    Users ||--o{ ContactRequests : "receives"

    Users ||--o{ Notifications : "receives"
    Users ||--o{ AuditLogs : "acts (actor)"
    Users ||--o{ AdminActions : "performs"
    Users ||--o{ Reports : "files (reporter)"
    Users ||--o{ Reports : "reported"
    Users ||--o{ RefreshTokens : "has"

    PaymentSettings ||--|| PlatformSettings : "singleton (separate)"
```

## 2. العلاقات الأساسية (نصاً)

| من | إلى | النوع | ملاحظات |
|---|---|---|---|
| Users | UserProfiles | 1 : 0..1 | فقط YoungMan |
| Users | GuardianProfiles | 1 : 0..1 | فقط Guardian |
| Users | IdentityDocuments | 1 : N | واحد `IsCurrent` فقط |
| Users | CovenantAcceptances | 1 : N | Unique لكل إصدار |
| Users | Subscriptions | 1 : N | لا تداخل Active |
| Users | PaymentSubmissions | 1 : N | Unique IdempotencyKey |
| Users | ContactRequests | 1 : N (مرتين) | Sender + Receiver |
| Users | RefreshTokens | 1 : N | Cascade |
| Cities | Profiles | 1 : N | Restrict |
| SubscriptionPlans | Subscriptions | 1 : N | Restrict |
| CovenantVersions | CovenantAcceptances | 1 : N | Restrict |

## 3. تدفق الحالات (State Machines)

### 3.1 الملف الشخصي
```
Incomplete ──submit──> PendingReview ──approve──> Approved
                        │                            │
                        └──reject──> Rejected          └──edit──> PendingReview (OQ-07)
Rejected ──resubmit──> PendingReview
Approved ──admin hide──> Hidden ──unhide──> Approved
```

### 3.2 الهوية
```
NotSubmitted ──upload──> Pending ──approve──> Approved
                            │
                            ├──reject──> Rejected ──reupload──> Pending
                            └──request resubmission──> RequiresResubmission ──reupload──> Pending
```

### 3.3 الاشتراك
```
PendingPayment ──submit payment──> PendingReview ──approve──> Active ──time passes──> Expired
                      │                │
                      │                └──reject──> Rejected ──new payment──> PendingReview
                      └──cancel──> Cancelled
Active ──admin cancel──> Cancelled
Active ──renew (pay)──> PendingReview (extends from EndsAt on approve)
```

### 3.4 الدفع
```
PendingReview ──approve──> Approved (terminal)
              ├──reject──> Rejected (terminal)
              └──request correction──> RequiresCorrection ──user resubmits──> PendingReview (new submission or same? OQ-14)
```

### 3.5 طلب التواصل
```
Pending ──accept──> Accepted (terminal)
        ├──reject──> Rejected (terminal)
        └──withdraw──> Withdrawn (terminal)
```

## 4. شروط الظهور في البحث (تذكير)

```
AccountStatus = Active
AND IdentityStatus = Approved
AND ProfileStatus = Approved
AND IsHidden = false
AND Subscription.Status = Active AND EndsAt > now
```

## 5. ملاحظات

- كل العلاقات `Restrict` ما عدا `RefreshTokens` (`Cascade`).
- لا حذف Hard لأي سجل مالي/قانوني.
- الفهارس الفلترية: `IsCurrent=1`، `IsActive=1` (الميثاق)، `Status=Pending` (طلبات التواصل).
