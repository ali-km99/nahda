# تصميم قاعدة البيانات — DATABASE-DESIGN

> **الحالة:** المرحلة 0 — مسودة للمراجعة والاعتماد
> **النسخة:** 0.1
> **التاريخ:** 2026-12-11
> **قاعدة:** لا تُنشأ Migrations قبل اعتماد هذا المستند.

---

## 1. قرارات تصميمية عامة

| القرار | القيمة | السبب |
|---|---|---|
| نوع المفتاح الأساسي | `uniqueidentifier` (Guid) لكل الجداول | أمان (لا تعداد)، مناسب للـ Public IDs |
| التخزين الزمني | UTC دائماً (`datetime2`) | منع التباس المناطق الزمنية |
| المبالغ | `decimal(18,2)` بالدينار الليبي | دقة مالية، لا Float |
| الحذف | لا Hard Delete للمستخدمين/المدفوعات/الاشتراكات/الطلبات/القبولات؛ Soft Delete للخطط/المدن فقط | الاحتفاظ بالسجلات المالية والقانونية |
| التسمية | PascalCase للكيانات، snake_case للأعمدة عبر EF Convention | اتساق مع EF Core |
| المصادقة | ASP.NET Core Identity على `ApplicationUser : IdentityUser<Guid>` | نضج، Lockout، Password Hashing جاهز |
| الملفات | مسارات فقط في DB، الملفات في تخزين خاص خارج Public | لا تخزين Binary في DB، لا وصول مباشر |
| الفهارس | Unique على الهاتف، IdempotencyKey، (UserId, CovenantVersionId)؛ فهارس على مسارات البحث والحصة | أداء ومنع تكرار |
| الاشتراكات المتداخلة | منع برمجي داخل Transaction + Lock + فحص قبل الإدخال | SQL Server لا يدعم Exclusion Constraints مباشرة |

### 1.1 ملاحظة Identity

جداول Identity القياسية (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`) تُنشأ عبر EF. الحقول الإضافية للمستخدم (نوع الحساب، الحالة، IP...) تُضاف على `ApplicationUser` أو في جدول `Users` منفصل مرتبط بـ `AspNetUsers.Id`.

**التوصية:** توسيع `ApplicationUser` مباشرة (أبسط، استعلام واحد) مع `RefreshTokens` منفصل. لا جدول `Users` مكرر — جدول `AspNetUsers` هو جدول `Users` فعلياً. (قرار مفتوح OQ-01 إن أردت فصلاً صارماً.)

---

## 2. ERD (مختصر — التفصيل في ERD.md)

```
Cities ──< UserProfiles >── Users (ApplicationUser)
Cities ──< GuardianProfiles >── Users
Users ──1:1── UserProfiles (YoungMan only)
Users ──1:1── GuardianProfiles (Guardian only)
Users ──1:N── IdentityDocuments
Users ──1:N── CovenantAcceptances >── CovenantVersions
Users ──1:N── Subscriptions >── SubscriptionPlans
Users ──1:N── PaymentSubmissions >── SubscriptionPlans
PaymentSubmissions ──1:N── PaymentReviews
Users ──1:N── ContactRequests (Sender) / (Receiver)
Users ──1:N── Notifications
Users ──1:N── AuditLogs (Actor)
Users ──1:N── AdminActions (Actor)
Users ──1:N── Reports (Reporter / Reported)
Users ──1:N── RefreshTokens
Users ──1:N── ProfileReviews
PaymentSettings (Singleton)
PlatformSettings (Singleton / Key-Value)
```

---

## 3. الكيانات بالتفصيل

### 3.1 ApplicationUser (AspNetUsers الموسّع) — جدول `Users`

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | Guid |
| PhoneNumber | nvarchar(20) | ✓ | **Unique**، مُطبّع بصيغة +218... |
| NormalizedPhoneNumber | nvarchar(20) | ✓ | **Unique**، للبحث (Identity) |
| PasswordHash | nvarchar(max) | — | Identity |
| SecurityStamp | nvarchar(max) | — | Identity |
| ConcurrencyStamp | nvarchar(max) | — | Identity |
| AccountType | int (Enum) | ✓ | YoungMan=1, Guardian=2 |
| AccountStatus | int (Enum) | ✓ | Active=1, Suspended=2, Banned=3 |
| FullName | nvarchar(200) | ✓ | اسم الحساب (يُنسخ للملف عند الإنشاء) |
| Email | nvarchar(256) | — | اختياري V1 (لا يُستخدم للتوثيق) |
| PhoneNumberConfirmed | bit | ✓ | false دائماً في V1 (لا SMS) |
| LockoutEnabled | bit | ✓ | true |
| LockoutEnd | datetimeoffset | — | Identity |
| AccessFailedCount | int | ✓ | Identity |
| LastLoginAt | datetime2 | — | UTC |
| LastLoginIp | nvarchar(45) | — | IPv4/IPv6 |
| LastUserAgent | nvarchar(500) | — | الجهاز/المتصفح |
| CreatedAt | datetime2 | ✓ | UTC |
| UpdatedAt | datetime2 | — | UTC |

**Indexes:** Unique على `NormalizedPhoneNumber`، Index على `AccountType, AccountStatus`.

> **قاعدة:** لا يُسمح برقم هاتف واحد لأكثر من حساب — يفرضه Unique + فحص برمجي برسالة خطأ آمنة (لا كشف وجود الرقم بالتفصيل؟ — قرار OQ-02).

### 3.2 Roles (AspNetRoles)

| العمود | النوع | ملاحظات |
|---|---|---|
| Id | uniqueidentifier PK | Guid |
| Name | nvarchar(256) | YoungMan / Guardian / Admin |
| NormalizedName | nvarchar(256) | **Unique** |
| ConcurrencyStamp | nvarchar(max) | Identity |

**Seed:** `Admin`, `YoungMan`, `Guardian`. تُربط الأدوار بالمستخدمين عبر `AspNetUserRoles`.

### 3.3 UserProfiles (ملف الشاب) — 1:1 مع Users

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | **Unique**، Cascade Delete ممنوع (Restrict) |
| FullName | nvarchar(200) | ✓ | |
| DateOfBirth | date | ✓ | التحقق: العمر ≥ 18 (A-02) |
| CityId | int FK → Cities | ✓ | Restrict |
| EducationLevel | int (Enum) | ✓ | None/Primary/Secondary/Diploma/Bachelor/Master/PhD |
| Occupation | nvarchar(200) | — | طبيعة العمل |
| MaritalStatus | int (Enum) | ✓ | Single/Divorced/Widowed |
| HasIndependentHousing | bit | ✓ | شرط الميثاق |
| HousingType | int (Enum) | — | Owned / Rented (يُطلب عند Has=true) |
| HousingCity | nvarchar(100) | — | مدينة السكن إن اختلفت |
| ProfileStatus | int (Enum) | ✓ | Incomplete/PendingReview/Approved/Rejected/Hidden |
| IsHidden | bit | ✓ | إخفاء إداري مستقل عن الحالة |
| RejectionReason | nvarchar(1000) | — | عند الرفض |
| SubmittedAt | datetime2 | — | آخر إرسال للمراجعة |
| ReviewedByUserId | uniqueidentifier FK → Users | — | Admin المراجع |
| ReviewedAt | datetime2 | — | UTC |
| CreatedAt | datetime2 | ✓ | |
| UpdatedAt | datetime2 | ✓ | |

**Indexes:** Index على `(ProfileStatus, CityId)` لمسار البحث؛ Index على `UserId` Unique.

### 3.4 GuardianProfiles (ملف ولي الأمر) — 1:1 مع Users

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | **Unique**، Restrict |
| GuardianName | nvarchar(200) | ✓ | |
| CityId | int FK → Cities | ✓ | Restrict |
| RelationshipToWard | int (Enum) | ✓ | Father/Brother/Uncle/Grandfather/Other |
| PreferredAgeMin | int | ✓ | 18–60 |
| PreferredAgeMax | int | ✓ | ≥ Min |
| RequiredQualifications | nvarchar(1000) | — | مؤهلات مطلوبة إن وجدت |
| PreferredEducationLevel | int (Enum) | — | اختياري |
| ProfileStatus | int (Enum) | ✓ | كملف الشاب |
| IsHidden | bit | ✓ | |
| RejectionReason | nvarchar(1000) | — | |
| SubmittedAt | datetime2 | — | |
| ReviewedByUserId | uniqueidentifier FK | — | |
| ReviewedAt | datetime2 | — | |
| CreatedAt | datetime2 | ✓ | |
| UpdatedAt | datetime2 | ✓ | |

**Indexes:** Index على `(ProfileStatus, CityId)`؛ Check Constraint: `PreferredAgeMax >= PreferredAgeMin`.

### 3.5 Cities

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | int PK (Identity) | ✓ | |
| NameAr | nvarchar(100) | ✓ | **Unique** |
| NameEn | nvarchar(100) | — | اختياري |
| IsActive | bit | ✓ | Soft Delete عبر IsActive=false |
| SortOrder | int | ✓ | ترتيب العرض |
| CreatedAt | datetime2 | ✓ | |

**Seed:** مدن ليبية رئيسية (طرابلس، بنغازي، مصراتة، الزاوية، الخمس، زليتن، سبها، البيضاء، طبرق، درنة، غريان، ترهونة، صرمان، الزنتان، نالوت، أوباري، الكفرة، سرت، الجفرة، مرزق، غات، تاورغاء، القرضابية، العزيزية، تاجوراء، جنزور، صبراتة، مسلاتة، بني وليد، إجدابيا، المرج، شحات، القبة، لبدة، القره بوللي، ودان، هون، الشاطئ، الجميل، رقدالين، العجيلات، ورفلة، قصر الأخيار، هراوة، بوقرين، وادي زمزم، الشويرف، براك الشاطئ، إدري، القطرون، أم الأرانب، وادي عتبة، الفقهاء، تمنهنت، سمنو، الشقيقة، أولاد أحمد، وادي تانزوفت، وادي آجال، وادي الشاطئ...). القائمة النهائية تُعتمد من الإدارة (OQ-03). قابلة للإضافة من لوحة الإدارة مستقبلاً.

### 3.6 IdentityDocuments

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | Restrict |
| DocumentType | int (Enum) | ✓ | NationalId / Passport / Other |
| FilePath | nvarchar(1000) | ✓ | مسار خاص (لا Public) |
| OriginalFileName | nvarchar(500) | ✓ | للعرض الإداري فقط |
| ContentType | nvarchar(100) | ✓ | MIME مُتحقق منه |
| SizeBytes | bigint | ✓ | ≤ 5MB (A-05) |
| Status | int (Enum) | ✓ | NotSubmitted/Pending/Approved/Rejected/RequiresResubmission |
| IsCurrent | bit | ✓ | المستند الحالي فقط (سجل تاريخي للبقية) |
| RejectionReason | nvarchar(1000) | — | عند الرفض/طلب إعادة |
| SubmittedAt | datetime2 | ✓ | UTC |
| ReviewedByUserId | uniqueidentifier FK | — | Admin |
| ReviewedAt | datetime2 | — | UTC |
| CreatedAt | datetime2 | ✓ | |

**Indexes:** Index على `(UserId, IsCurrent)`؛ Index على `(Status, SubmittedAt)` لقائمة الإدارة. **Unique Filtered:** مستند `IsCurrent=1` واحد لكل مستخدم (Filtered Index).

### 3.7 ProfileReviews (سجل مراجعات الملف)

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | Restrict |
| ProfileType | int (Enum) | ✓ | YoungMan / Guardian |
| PreviousStatus | int (Enum) | ✓ | |
| NewStatus | int (Enum) | ✓ | |
| Decision | int (Enum) | ✓ | Approved / Rejected / Hidden / Unhidden |
| Reason | nvarchar(1000) | — | إلزامي عند الرفض |
| ReviewedByUserId | uniqueidentifier FK | ✓ | Admin |
| ReviewedAt | datetime2 | ✓ | UTC |

Append-Only. Index على `(UserId, ReviewedAt)`.

### 3.8 CovenantVersions

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| VersionNumber | nvarchar(20) | ✓ | **Unique**، مثل "1.0" |
| TitleAr | nvarchar(200) | ✓ | |
| ContentAr | nvarchar(max) | ✓ | **غير قابل للتعديل بعد النشر** |
| EffectiveFrom | datetime2 | ✓ | UTC |
| IsActive | bit | ✓ | الإصدار الحالي واحد فقط |
| CreatedByUserId | uniqueidentifier FK | ✓ | Admin |
| CreatedAt | datetime2 | ✓ | |

**Unique Filtered:** `IsActive=1` واحد فقط (Filtered Index).

### 3.9 CovenantAcceptances (Append-Only)

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | Restrict |
| CovenantVersionId | uniqueidentifier FK | ✓ | Restrict |
| AcceptedAt | datetime2 | ✓ | UTC |
| IpAddress | nvarchar(45) | ✓ | |
| UserAgent | nvarchar(500) | — | |

**Unique:** `(UserId, CovenantVersionId)`. لا Update/Delete أبداً.

### 3.10 SubscriptionPlans

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| NameAr | nvarchar(200) | ✓ | مثل "اشتراك شهري — شاب" |
| TargetAccountType | int (Enum) | ✓ | PlanTargetAccountType: YoungMan / Guardian / Both |
| PriceLYD | decimal(18,2) | ✓ | **> 0**، Seed: 20.00 |
| DurationDays | int | ✓ | **> 0**، Seed: 30 |
| MonthlyContactLimit | int | ✓ | **≥ 0**، Seed: 5 |
| IsActive | bit | ✓ | Soft Delete عبر false |
| SortOrder | int | ✓ | |
| CreatedAt | datetime2 | ✓ | |
| UpdatedAt | datetime2 | ✓ | |

**Seed (V1):** خطة للشباب (20/30/5) + خطة لأولياء الأمور (20/30/5). قابلة للتعديل من الإدارة دون كود.

### 3.11 Subscriptions

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | Restrict |
| PlanId | uniqueidentifier FK | ✓ | Restrict (لا حذف خطة مستخدمة) |
| Status | int (Enum) | ✓ | PendingPayment/PendingReview/Active/Expired/Rejected/Cancelled |
| StartsAt | datetime2 | — | UTC (عند التفعيل) |
| EndsAt | datetime2 | — | UTC (= StartsAt + DurationDays) |
| PriceLYD | decimal(18,2) | ✓ | Snapshot من الخطة |
| DurationDays | int | ✓ | Snapshot |
| MonthlyContactLimit | int | ✓ | Snapshot |
| CancelledAt | datetime2 | — | UTC |
| CancellationReason | nvarchar(1000) | — | |
| CreatedAt | datetime2 | ✓ | |
| UpdatedAt | datetime2 | ✓ | |

**Indexes:** Index على `(UserId, Status)`؛ Index على `(Status, EndsAt)` لمهمة انتهاء الاشتراكات. **منع التداخل:** فحص برمجي داخل Transaction (لا اشتراك Active/PendingReview آخر لنفس المستخدم) + Lock على صفوف المستخدم.

### 3.12 PaymentSettings (Singleton — صف واحد Id=1)

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | int PK | ✓ | دائماً 1 |
| PlatformBankName | nvarchar(200) | ✓ | اسم مصرف المنصة |
| PlatformAccountNumber | nvarchar(100) | ✓ | رقم حساب المنصة |
| PlatformAccountName | nvarchar(200) | ✓ | اسم صاحب حساب المنصة |
| PlatformIban | nvarchar(100) | — | إن وجد |
| InstructionsAr | nvarchar(2000) | ✓ | تعليمات التحويل للمستخدم |
| IsActive | bit | ✓ | إيقاف استقبال دفعات |
| UpdatedAt | datetime2 | ✓ | |
| UpdatedByUserId | uniqueidentifier FK | ✓ | Admin |

### 3.13 PaymentSubmissions

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | Restrict |
| PlanId | uniqueidentifier FK | ✓ | Restrict |
| SubscriptionId | uniqueidentifier FK | ✓ | يُنشأ عند بدء الشراء بحالة PendingPayment، ثم يُربط بإرسال الدفع؛ يتحول PendingReview عند الإرسال |
| AmountLYD | decimal(18,2) | ✓ | **Snapshot Server-side من الخطة** |
| BankName | nvarchar(200) | ✓ | مصرف المُحوِّل |
| SenderAccountNumber | nvarchar(100) | ✓ | رقم الحساب المُحوِّل منه |
| SenderAccountName | nvarchar(200) | ✓ | صاحب الحساب |
| TransactionReference | nvarchar(200) | — | مرجع العملية إن وجد |
| ReceiptFilePath | nvarchar(1000) | ✓ | تخزين خاص |
| ReceiptContentType | nvarchar(100) | ✓ | |
| ReceiptSizeBytes | bigint | ✓ | ≤ 5MB |
| Status | int (Enum) | ✓ | PendingReview/Approved/Rejected/RequiresCorrection |
| IdempotencyKey | nvarchar(100) | ✓ | **Unique** — يولده العميل، يمنع الإرسال المزدوج |
| SubmittedAt | datetime2 | ✓ | UTC |
| ReviewedByUserId | uniqueidentifier FK | — | Admin |
| ReviewedAt | datetime2 | — | UTC |
| RejectionReason | nvarchar(1000) | — | إلزامي عند الرفض/طلب التصحيح |
| CreatedAt | datetime2 | ✓ | |

**Indexes:** Unique على `IdempotencyKey`؛ Index على `(UserId, SubmittedAt)`؛ Index على `(Status, SubmittedAt)` لقائمة الإدارة.

### 3.14 PaymentReviews (سجل قرارات الدفع)

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| PaymentSubmissionId | uniqueidentifier FK | ✓ | Restrict |
| Decision | int (Enum) | ✓ | Approved / Rejected / RequiresCorrection |
| Reason | nvarchar(1000) | — | إلزامي عند الرفض/التصحيح |
| ReviewedByUserId | uniqueidentifier FK | ✓ | Admin |
| ReviewedAt | datetime2 | ✓ | UTC |

Append-Only. Index على `(PaymentSubmissionId, ReviewedAt)`.

### 3.15 ContactRequests

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| SenderUserId | uniqueidentifier FK | ✓ | الشاب — Restrict |
| ReceiverUserId | uniqueidentifier FK | ✓ | ولي الأمر — Restrict |
| Status | int (Enum) | ✓ | Pending/Accepted/Rejected/Withdrawn |
| Message | nvarchar(500) | — | رسالة اختيارية وفق OQ-17 |
| SentAt | datetime2 | ✓ | UTC |
| RespondedAt | datetime2 | — | UTC |
| ResponseReason | nvarchar(1000) | — | اختياري عند الرفض |
| QuotaPeriodStart | datetime2 | ✓ | بداية نافذة الحصة (لمنع التجاوز) |
| CreatedAt | datetime2 | ✓ | |

**Constraints:**
- Check: `SenderUserId <> ReceiverUserId`.
- **Unique Filtered:** طلب `Pending` واحد فقط من نفس المُرسل لنفس المستقبل (Filtered Index على `Status=Pending`).
- **Indexes:** `(SenderUserId, SentAt)` لعدّ الحصة؛ `(ReceiverUserId, Status)` لقائمة الوارد؛ `(SenderUserId, Status)` لقائمة الصادر.

**منع تجاوز الحصة:** عدّ الطلبات داخل Transaction مع Lock + Unique على `(SenderUserId, QuotaPeriodStart, Sequence)`؟ التوصية: جدول `ContactQuotaCounters` أو عدّ فوري مع `SERIALIZABLE`/Lock على صف الاشتراك. التفصيل في ARCHITECTURE §6.

### 3.16 Notifications

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | Restrict |
| Type | int (Enum) | ✓ | IdentityApproved, PaymentApproved, ContactReceived... |
| TitleAr | nvarchar(200) | ✓ | |
| BodyAr | nvarchar(1000) | ✓ | |
| RelatedEntityType | nvarchar(100) | — | مثل "PaymentSubmission" |
| RelatedEntityId | uniqueidentifier | — | |
| IsRead | bit | ✓ | |
| ReadAt | datetime2 | — | |
| CreatedAt | datetime2 | ✓ | |

Index على `(UserId, IsRead, CreatedAt)`.

### 3.17 AuditLogs (Append-Only)

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | bigint PK (Identity) | ✓ | ترتيب زمني |
| ActorUserId | uniqueidentifier FK | — | null للنظام |
| Action | nvarchar(100) | ✓ | مثل "Payment.Approved", "User.Suspended" |
| EntityType | nvarchar(100) | ✓ | |
| EntityId | nvarchar(100) | — | Guid كـ String |
| Details | nvarchar(max) | — | JSON **مُعقّم** (لا كلمات مرور/رموز/مستندات) |
| IpAddress | nvarchar(45) | — | |
| UserAgent | nvarchar(500) | — | |
| CreatedAt | datetime2 | ✓ | UTC |

Index على `(EntityType, EntityId)`؛ Index على `(ActorUserId, CreatedAt)`؛ Index على `CreatedAt`. لا Update/Delete.

### 3.18 AdminActions

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| AdminUserId | uniqueidentifier FK | ✓ | Restrict |
| Action | nvarchar(100) | ✓ | مثل "Subscription.Extended", "Plan.PriceChanged" |
| TargetEntityType | nvarchar(100) | ✓ | |
| TargetEntityId | nvarchar(100) | — | |
| BeforeSnapshot | nvarchar(max) | — | JSON قبل التغيير |
| AfterSnapshot | nvarchar(max) | — | JSON بعد التغيير |
| Reason | nvarchar(1000) | — | |
| IpAddress | nvarchar(45) | — | |
| CreatedAt | datetime2 | ✓ | UTC |

**الفرق عن AuditLogs:** `AdminActions` = إجراءات إدارية تجارية (تمديد/إلغاء/تعديل سعر) مع Before/After؛ `AuditLogs` = سجل أمني عام (دخول/خروج/رفع/قرارات). كلاهما يُكتب في نفس Transaction. (OQ-10: إمكانية الدمج إن رأيت التكرار غير مبرر.)

### 3.19 Reports

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| ReporterUserId | uniqueidentifier FK | ✓ | Restrict |
| ReportedUserId | uniqueidentifier FK | ✓ | Restrict |
| ReportedProfileId | uniqueidentifier | — | إن كان البلاغ على ملف (مرجع للـ Profile؛ نوع الملف يحدد عبر بيانات المستخدم) |
| ReportedContactRequestId | uniqueidentifier FK → ContactRequests | — | إن كان البلاغ على طلب تواصل |
| Reason | int (Enum) | ✓ | InappropriateContent / FakeProfile / Harassment / Other |
| Details | nvarchar(2000) | — | |
| Status | int (Enum) | ✓ | Pending/Reviewed/ActionTaken/Dismissed |
| ReviewedByUserId | uniqueidentifier FK | — | Admin |
| ReviewedAt | datetime2 | — | |
| AdminNote | nvarchar(1000) | — | |
| CreatedAt | datetime2 | ✓ | |

Index على `(Status, CreatedAt)`؛ Index على `(ReportedUserId, Status)`.

### 3.20 RefreshTokens

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Id | uniqueidentifier PK | ✓ | |
| UserId | uniqueidentifier FK | ✓ | Cascade Delete مسموح (توكنات فقط) |
| TokenHash | nvarchar(500) | ✓ | **Unique** — SHA-256 للتوكن |
| ExpiresAt | datetime2 | ✓ | UTC (7–30 يوماً) |
| RevokedAt | datetime2 | — | عند الخروج/التدوير |
| ReplacedByTokenId | uniqueidentifier FK | — | سلسلة التدوير |
| IpAddress | nvarchar(45) | — | |
| UserAgent | nvarchar(500) | — | |
| CreatedAt | datetime2 | ✓ | |

Index على `(UserId, ExpiresAt)`. مهمة دورية لحذف المنتهية.

### 3.21 PlatformSettings (Key-Value)

| العمود | النوع | Required | ملاحظات |
|---|---|---|---|
| Key | nvarchar(100) PK | ✓ | مثل `DefaultContactLimit`, `MaintenanceMode` |
| Value | nvarchar(1000) | ✓ | |
| DescriptionAr | nvarchar(500) | — | |
| UpdatedAt | datetime2 | ✓ | |
| UpdatedByUserId | uniqueidentifier FK | ✓ | Admin |

**Seed:** `DefaultContactLimit=5`, `MaintenanceMode=false`, `PlatformNameAr=منصة النهضة لزواج الشباب الليبي`.

> **فصل المسؤوليات:** الأسعار/المدد/الحدود → `SubscriptionPlans`؛ بيانات مصرف المنصة → `PaymentSettings`؛ إعدادات عامة → `PlatformSettings`. لا تكرار.

---

## 4. Enums المعتمدة

| Enum | القيم |
|---|---|
| AccountType | YoungMan=1, Guardian=2 |
| AccountStatus | Active=1, Suspended=2, Banned=3 |
| PlanTargetAccountType | YoungMan=1, Guardian=2, Both=3 |
| ProfileStatus | Incomplete=1, PendingReview=2, Approved=3, Rejected=4, Hidden=5 |
| IdentityStatus | NotSubmitted=1, Pending=2, Approved=3, Rejected=4, RequiresResubmission=5 |
| SubscriptionStatus | PendingPayment=1, PendingReview=2, Active=3, Expired=4, Rejected=5, Cancelled=6 |
| PaymentStatus | PendingReview=1, Approved=2, Rejected=3, RequiresCorrection=4 |
| ContactRequestStatus | Pending=1, Accepted=2, Rejected=3, Withdrawn=4 |
| DocumentType | NationalId=1, Passport=2, Other=3 |
| EducationLevel | None=1, Primary=2, Secondary=3, Diploma=4, Bachelor=5, Master=6, PhD=7 |
| MaritalStatus | Single=1, Divorced=2, Widowed=3 |
| HousingType | Owned=1, Rented=2 |
| RelationshipToWard | Father=1, Brother=2, Uncle=3, Grandfather=4, Other=5 |
| ReportReason | InappropriateContent=1, FakeProfile=2, Harassment=3, Other=4 |
| ReportStatus | Pending=1, Reviewed=2, ActionTaken=3, Dismissed=4 |
| NotificationType | IdentityApproved, IdentityRejected, ProfileApproved, ProfileRejected, PaymentApproved, PaymentRejected, PaymentRequiresCorrection, SubscriptionActivated, SubscriptionExpired, ContactReceived, ContactAccepted, ContactRejected, AccountSuspended, ReportReviewed, CovenantUpdated |

---

## 5. العلاقات و Delete Behavior

| العلاقة | Cardinality | Delete Behavior | السبب |
|---|---|---|---|
| Users → UserProfiles | 1:1 | Restrict | لا حذف مستخدم أصلاً |
| Users → GuardianProfiles | 1:1 | Restrict | |
| Users → IdentityDocuments | 1:N | Restrict | سجل قانوني |
| Users → CovenantAcceptances | 1:N | Restrict | Append-Only |
| Users → Subscriptions | 1:N | Restrict | سجل مالي |
| Users → PaymentSubmissions | 1:N | Restrict | سجل مالي |
| Users → ContactRequests (Sender/Receiver) | 1:N | Restrict | سجل تواصل |
| Users → Notifications | 1:N | Restrict | |
| Users → AuditLogs/AdminActions | 1:N | Restrict | سجل تدقيق |
| Users → RefreshTokens | 1:N | Cascade | التوكنات تُحذف مع المستخدم فقط |
| Cities → Profiles | 1:N | Restrict | لا حذف مدينة مستخدمة |
| SubscriptionPlans → Subscriptions/Payments | 1:N | Restrict | لا حذف خطة مستخدمة |
| CovenantVersions → Acceptances | 1:N | Restrict | لا حذف إصدار مقبول |
| PaymentSubmissions → PaymentReviews | 1:N | Restrict | |

**قاعدة عامة:** `Restrict` افتراضياً لكل شيء؛ `Cascade` فقط للتوكنات والعلاقات الفرعية الآمنة.

---

## 6. قيود إضافية (Check Constraints)

- `PriceLYD > 0`, `DurationDays > 0`, `MonthlyContactLimit >= 0` على الخطط.
- `PreferredAgeMax >= PreferredAgeMin` على ملف ولي الأمر.
- `SenderUserId <> ReceiverUserId` على طلبات التواصل.
- `AmountLYD > 0` على الدفعات.
- `SizeBytes > 0` على المستندات.

---

## 7. Seed Data المطلوب

1. الأدوار: Admin / YoungMan / Guardian.
2. مستخدم Admin أول (يُنشأ عبر CLI/Seed آمن مع كلمة مرور من Environment — لا كلمة مرور ثابتة في الكود).
3. خطتا اشتراك (شاب + ولي أمر): 20 LYD / 30 يوم / 5 طلبات.
4. `PaymentSettings` صف واحد (بيانات مصرف المنصة — تُدخل من الإدارة، لا قيم حقيقية في الكود).
5. `PlatformSettings` القيم الافتراضية.
6. إصدار الميثاق 1.0 (المحتوى يُعتمد من الإدارة).
7. قائمة المدن الليبية (OQ-03).

---

## 8. ملاحظات تنفيذية

- **لا Migrations قبل الاعتماد** — هذا المستند هو المرجع.
- الفهارس الفلترية (Filtered Indexes) للـ Unique المشروط (IsCurrent، IsActive، Pending).
- منع التداخل ومنع تجاوز الحصة: منطق Transaction + Lock في Application Layer، مدعوم بفهارس Unique حيث أمكن.
- كل Migration لاحقة تُراجع مقابل هذا المستند.
