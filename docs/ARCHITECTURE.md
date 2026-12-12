# المعمارية — ARCHITECTURE

> **الحالة:** المرحلة 0 — مسودة للمراجعة والاعتماد
> **النسخة:** 0.1
> **التاريخ:** 2026-12-11

---

## 1. نظرة عامة

Clean Architecture **عملي ومنظم** — لا تعقيد زائد، لا Abstractions غير ضرورية.

```
┌─────────────────────────────────────────────────┐
│  Vue 3 SPA (TypeScript, Pinia, Vuetify)         │
│  RTL Arabic — Responsive                        │
└──────────────────┬──────────────────────────────┘
                   │ HTTPS / JSON / JWT
┌──────────────────▼──────────────────────────────┐
│  Nahda.Api (Controllers, Middleware, Extensions)│
│  - Thin Controllers (Auth, Validation, Mapping) │
│  - Global Exception Handler (ProblemDetails)    │
│  - Rate Limiting, CORS, Trusted Proxies         │
└──────────────────┬──────────────────────────────┘
                   │ Application Services
┌──────────────────▼──────────────────────────────┐
│  Nahda.Application (Features, Common, Interfaces)│
│  - Use Cases / Services (Business Logic هنا)    │
│  - FluentValidation Validators                  │
│  - DTOs (لا Entities في الـ API)                │
│  - Transactions للعمليات الحساسة                │
└──────────────────┬──────────────────────────────┘
                   │ EF Core / FileStorage / JWT
┌──────────────────▼──────────────────────────────┐
│  Nahda.Infrastructure (Persistence, Identity,   │
│  FileStorage, Services)                         │
│  - DbContext + Configurations + Migrations      │
│  - Private File Storage (خارج wwwroot)          │
│  - Token Service, Audit Service, Notification   │
└──────────────────┬──────────────────────────────┘
                   │
┌──────────────────▼──────────────────────────────┐
│  Nahda.Domain (Entities, Enums, ValueObjects)   │
│  - لا اعتماديات خارجية                         │
└─────────────────────────────────────────────────┘
```

### 1.1 قواعد الاعتماديات

- `Domain` لا يعتمد على أي مشروع آخر.
- `Application` يعتمد على `Domain` فقط (+ Interfaces).
- `Infrastructure` يعتمد على `Application` + `Domain`.
- `Api` يعتمد على `Application` + `Infrastructure` (للتسجيل DI فقط).
- **لا Business Logic في Controllers** — Controllers تستدعي Services وتُرجع DTOs.

---

## 2. Backend — بنية المشاريع

```
Nahda.sln
├── Nahda.Api/
│   ├── Controllers/        (Auth, Profiles, Payments, ...)
│   ├── Middleware/         (ExceptionHandler, Audit, ...)
│   ├── Extensions/         (ServiceCollection, Swagger, ...)
│   ├── Program.cs
│   └── appsettings.json
├── Nahda.Application/
│   ├── Features/
│   │   ├── Authentication/
│   │   ├── Profiles/
│   │   ├── IdentityVerification/
│   │   ├── Covenant/
│   │   ├── Subscriptions/
│   │   ├── Payments/
│   │   ├── ContactRequests/
│   │   ├── Notifications/
│   │   ├── Reports/
│   │   └── Administration/
│   ├── Common/             (DTOs, Pagination, Results)
│   └── Interfaces/         (IApplicationDbContext, IFileStorage, ...)
├── Nahda.Domain/
│   ├── Entities/
│   ├── Enums/
│   ├── ValueObjects/       (PhoneNumber, Money — عند الحاجة)
│   └── Exceptions/
├── Nahda.Infrastructure/
│   ├── Persistence/        (DbContext, Configurations, Migrations)
│   ├── Identity/           (UserManager, TokenService)
│   ├── FileStorage/        (Local Private Storage)
│   └── Services/           (Audit, Notification, SubscriptionGuard)
└── Nahda.Tests/
    ├── UnitTests/
    └── IntegrationTests/   (Testcontainers — SQL Server)
```

### 2.1 قرارات معمارية

| القرار | التوصية | السبب |
|---|---|---|
| MediatR | **لا** في V1 | Services مباشرة أبسط؛ MediatR يُضاف عند الحاجة |
| Repository Pattern | **محدود** — DbContext مباشرة عبر `IApplicationDbContext`؛ Repositories فقط للاستعلامات المعقدة (Discovery) | تجنب Abstractions غير ضرورية |
| Mapping | Manual Mapping أو Mapster | لا AutoMapper (Overhead) |
| Validation | FluentValidation في Application | فصل عن Controllers |
| Transactions | `IDbTransaction` / EF ExecutionStrategy للعمليات الحساسة | اعتماد الدفع، الحصة، منع التداخل |
| File Storage | `IFileStorage` + Local Implementation (خارج wwwroot) | قابلية الانتقال لـ S3 لاحقاً دون تغيير الكود |
| Background Jobs | Hosted Service لانتهاء الاشتراكات + تنظيف التوكنات | لا اعتماد على طلبات المستخدم |

---

## 3. Frontend — بنية المشروع

```
src/
├── app/
│   ├── router/             (Routes + Guards)
│   ├── layouts/            (Public, YoungMan, Guardian, Admin)
│   └── plugins/            (Vuetify, Pinia)
├── core/
│   ├── api/                (Axios Instance + Interceptors)
│   ├── auth/               (Token Store, Refresh Logic)
│   ├── guards/             (Route Guards: Auth, Role, Subscription)
│   └── permissions/        (Role Helpers)
├── modules/
│   ├── authentication/
│   ├── profile/
│   ├── identity/
│   ├── covenant/
│   ├── subscriptions/
│   ├── payments/
│   ├── discovery/          (تصفح الأسر — للشاب)
│   ├── contact-requests/
│   ├── notifications/
│   └── admin/              (dashboard, users, profiles, payments, ...)
├── shared/
│   ├── components/         (DataTable, FormField, EmptyState...)
│   ├── composables/
│   ├── types/
│   └── utils/
├── assets/
└── i18n/                   (العربية فقط V1 — بنية جاهزة للتعدد)
```

### 3.1 قرارات Frontend

| القرار | التوصية |
|---|---|
| Vuetify + Tailwind | **Vuetify أساسي** للـ UI؛ Tailwind للـ Utilities فقط إن لزم — أو إسقاط Tailwind (OQ-11) |
| RTL | `dir="rtl"` + Vuetify RTL من البداية |
| State | Pinia (Auth Store + Subscription Store + Notification Store) |
| API | Axios مع Interceptor لتجديد التوكن + معالجة 401 |
| Guards | Auth Guard + Role Guard + Subscription Guard (UX فقط — الحماية الحقيقية في Backend) |
| Forms | Vuetify Forms + Validation Rules مطابقة للـ Backend |
| States | Loading / Error / Empty / Success واضحة في كل شاشة |

---

## 4. المصادقة والتفويض

### 4.1 JWT

- Access Token: 15 دقيقة، Claims: `sub` (UserId)، `phone`، `accountType`، `role`.
- Refresh Token: 7–30 يوماً، **مخزن Hash في DB**، Rotation عند كل استخدام، إبطال عند الخروج.
- التوقيع: Symmetric Key من Environment (لا في الكود).

### 4.2 التفويض

- Roles: `YoungMan`, `Guardian`, `Admin`.
- Policies: `RequireActiveSubscription`, `RequireApprovedProfile`, `RequireApprovedIdentity`, `RequireAdmin`.
- كل Policy تُفحص في Backend — Frontend Guards للـ UX فقط.

### 4.3 حماية إضافية

- Rate Limiting (ASP.NET Core Rate Limiting Middleware).
- Lockout تدريجي بعد محاولات فاشلة (Identity Lockout).
- Trusted Proxies: ضبط `ForwardedHeaders` مع قائمة Proxies موثوقة فقط — لا ثقة عمياء بـ `X-Forwarded-For`.
- CORS: Origins محددة، HTTPS فقط.
- Headers أمنية: CSP, HSTS, X-Content-Type-Options, X-Frame-Options.

---

## 5. الملفات والتخزين

| البند | القرار |
|---|---|
| الموقع | مجلد خاص خارج `wwwroot` (مثل `App_Data/uploads/`) |
| الوصول | لا Static Files للمستندات؛ تنزيل عبر Controller + Authorization + Signed URL |
| التحقق | Extension + MIME + Magic Bytes + حجم ≤ 5MB |
| التسمية | Guid + Extension (لا اسم المستخدم الأصلي في المسار) |
| المسح | فحص أساسي (نوع/حجم)؛ Antivirus اختياري V1.1 |
| الاحتفاظ | سياسة احتفاظ موثقة (OQ-18) |

---

## 6. العمليات الحساسة (Transactions)

### 6.1 اعتماد الدفع (Transaction واحدة)

```
BEGIN TRANSACTION
  Lock PaymentSubmission row (UPDLOCK)
  Verify Status = PendingReview (else 409)
  Verify no overlapping Active subscription (else 409)
  Update Payment → Approved + Review record
  Create/Extend Subscription (from max(EndsAt, now) + DurationDays)
  Create Notification
  Create AuditLog + AdminAction
COMMIT
```

### 6.2 منع تجاوز حصة التواصل

```
BEGIN TRANSACTION
  Lock Subscription row
  Count ContactRequests in current 30-day window
  If count >= limit → 409 QUOTA_EXCEEDED
  Insert ContactRequest
COMMIT
```

### 6.3 منع الاشتراك المتداخل

- فحص قبل الإدخال + Lock على صفوف المستخدم + Unique Filtered حيث أمكن.
- مهمة دورية: `Expired` للاشتراكات المنتهية (Hosted Service كل ساعة).

---

## 7. التسجيل والتدقيق

- **AuditLogs:** كل الأحداث الأمنية (دخول فاشل، رفع، قرارات، عروض مستندات).
- **AdminActions:** الإجراءات الإدارية التجارية مع Before/After.
- **لا تسجيل:** كلمات مرور، رموز تحقق، محتوى مستندات، بيانات حساسة.
- Structured Logging (Serilog) + لا PII في Logs.

---

## 8. البيئات والنشر

| البند | القرار |
|---|---|
| التطوير | SQL Server Local / Docker، Swagger مفعّل |
| الإنتاج | HTTPS، Secrets من Environment، Swagger معطّل أو محمي |
| Migrations | EF Migrations — تُراجع قبل النشر |
| Backup | نسخ احتياطي دوري لقاعدة البيانات + ملفات الرفع |
| Health Check | `/health` (DB + Storage) |

---

## 9. ما لن يُفعل (تجنب التعقيد)

- لا MediatR في V1.
- لا Repository لكل Entity.
- لا Event Sourcing / CQRS.
- لا Microservices.
- لا Cache Layer في V1 (يُضاف عند الحاجة).
- لا دفع إلكتروني آلي.
