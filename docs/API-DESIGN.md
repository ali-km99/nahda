# تصميم واجهات API — API-DESIGN

> **الحالة:** المرحلة 0 — مسودة للمراجعة والاعتماد
> **النسخة:** 0.1
> **التاريخ:** 2026-12-11
> **المسار الأساسي:** `/api/v1`

---

## 1. مبادئ عامة

| البند | القرار |
|---|---|
| النمط | RESTful، JSON |
| الإصدار | URL Versioning: `/api/v1` |
| المصادقة | Bearer JWT قصير العمر + Refresh Token دوّار في Cookie من نوع HttpOnly/Secure/SameSite=Strict (OQ-15) |
| التفويض | Role-Based + Policy-Based |
| الأخطاء | ProblemDetails (RFC 7807) بصيغة موحدة |
| الترقيم | Pagination: `page`, `pageSize` (افتراضي 20، أقصى 100) + `totalCount` |
| التواريخ | ISO 8601 UTC |
| المبالغ | أرقام (decimal) بالدينار الليبي، لا Strings |
| التسمية | camelCase في JSON |
| التوثيق | Swagger / OpenAPI 3 في `/swagger` (بيئة التطوير فقط) |

### 1.1 صيغة الخطأ الموحدة

```json
{
  "type": "https://api.nahda.example/errors/validation",
  "title": "خطأ في التحقق",
  "status": 400,
  "code": "VALIDATION_ERROR",
  "detail": "بيانات الإدخال غير صحيحة.",
  "errors": { "phoneNumber": ["رقم الهاتف غير صالح."] },
  "traceId": "00-..."
}
```

### 1.2 أكواد الحالة

| الكود | الاستخدام |
|---|---|
| 200 / 201 | نجاح / إنشاء |
| 400 | تحقق فاشل (Validation) |
| 401 | غير مصادق |
| 403 | مصادق لكن بلا صلاحية |
| 404 | غير موجود |
| 409 | تعارض (هاتف مكرر، دفع مكرر، حصة ممتلئة، اشتراك متداخل) |
| 422 | منطق أعمال مرفوض (اشتراك منتهٍ، ملف غير معتمد) |
| 429 | تجاوز Rate Limit |
| 500 | خطأ داخلي |

### 1.3 الترويسات

- `Authorization: Bearer {accessToken}`
- `X-Request-Id` (اختياري — للتتبع)
- `Idempotency-Key` (لـ POST /payments/submit — يمنع الإرسال المزدوج)

---

## 2. Authentication

| Method | Path | Auth | الوصف |
|---|---|---|---|
| POST | `/auth/register` | عام | تسجيل شاب/ولي أمر برقم الهاتف |
| POST | `/auth/login` | عام | دخول برقم الهاتف + كلمة المرور |
| POST | `/auth/refresh` | HttpOnly Refresh Cookie | تدوير Refresh Token وإصدار Access جديد |
| POST | `/auth/logout` | Bearer | إبطال Refresh Token الحالي |
| GET | `/auth/me` | Bearer | بيانات المستخدم الأساسية + حالته |
| POST | `/auth/change-password` | Bearer | تغيير كلمة المرور (مُضاف — مُبرر: مذكور نصاً دون مسار) |
| POST | `/auth/forgot-password` | عام | طلب استعادة (تصميم جاهز لـ OTP — OQ-16) |
| POST | `/auth/reset-password` | عام + Token | إعادة تعيين كلمة المرور |

### 2.1 POST /auth/register

**Request:**
```json
{
  "phoneNumber": "+218911234567",
  "password": "********",
  "fullName": "أحمد محمد",
  "accountType": "YoungMan"
}
```

**Response 202 (same for a new or already-registered phone):**
```json
{ "message": "إذا كانت بيانات التسجيل صالحة، يمكنك محاولة تسجيل الدخول." }
```

لا يُعاد Token من التسجيل؛ يسجل المستخدم الدخول عبر `/auth/login` بعد ذلك. توحيد الاستجابة يمنع كشف وجود الرقم (OQ-02). أخطاء صيغة الرقم وكلمة المرور ونوع الحساب تُعاد كـ`400 VALIDATION_ERROR` دون ذكر ما إذا كان الرقم مسجلاً.

كلمة المرور لا تقل عن 12 محرفاً وتحتوي حرفاً كبيراً وصغيراً ورقماً ورمزاً غير أبجدي رقمي. نوع الحساب محصور في `YoungMan` أو `Guardian`.

### 2.2 POST /auth/login

**Request:** `{ "phoneNumber": "...", "password": "..." }`
**Response 200:** بيانات المستخدم الأساسية + Access Token قصير العمر؛ يُرسل Refresh Token حصراً في Cookie باسم `__Host-nahda-refresh` (HttpOnly, Secure, SameSite=Strict, Path=/).
**Errors:** `401 INVALID_CREDENTIALS` (رسالة موحدة لا تكشف السبب)، `403 ACCOUNT_UNAVAILABLE`، `429 TOO_MANY_ATTEMPTS`.

### 2.3 GET /auth/me

**Current Phase 2 response:**
```json
{
  "userId": "...",
  "phoneNumber": "+218...",
  "fullName": "...",
  "accountType": "YoungMan",
  "accountStatus": "Active"
}
```

Profile, identity, covenant, and subscription summaries will be added only when their corresponding lifecycle services are implemented and tested.

---

## 3. Profiles

| Method | Path | Auth | الوصف |
|---|---|---|---|
| GET | `/profiles/me` | Bearer | ملف المستخدم الحالي |
| PUT | `/profiles/me` | Bearer | تحديث الملف |
| POST | `/profiles/me/submit` | Bearer | إرسال الملف للمراجعة |
| GET | `/profiles/me/status` | Bearer | حالة الملف + الهوية + الميثاق + الاشتراك |
| GET | `/profiles/guardians` | Bearer (YoungMan + اشتراك Active) | قائمة الأسر المعتمدة (بحث/تصفية) |
| GET | `/profiles/guardians/{id}` | Bearer (YoungMan + اشتراك Active) | تفاصيل أسرة واحدة (حقول مسموحة فقط) |

### 3.1 PUT /profiles/me (شاب)

```json
{
  "fullName": "...",
  "dateOfBirth": "1995-03-15",
  "cityId": 1,
  "educationLevel": "Bachelor",
  "occupation": "مهندس",
  "maritalStatus": "Single",
  "hasIndependentHousing": true,
  "housingType": "Rented",
  "housingCity": "طرابلس"
}
```

### 3.2 GET /profiles/guardians (Query)

```
?cityId=1&minAge=20&maxAge=35&educationLevel=Bachelor&page=1&pageSize=20
```

**Response:** قائمة بالحقول المسموحة فقط (لا اسم ولي الأمر الكامل؟ — OQ-13):

```json
{
  "items": [
    {
      "guardianProfileId": "...",
      "city": "طرابلس",
      "preferredAgeMin": 22,
      "preferredAgeMax": 30,
      "requiredQualifications": "مؤهل جامعي",
      "covenantCommitted": true
    }
  ],
  "totalCount": 42,
  "page": 1,
  "pageSize": 20
}
```

> **خصوصية:** لا صور، لا هواتف، لا مستندات، لا أسماء كاملة في القائمة (تُحدد بدقة OQ-13).

---

## 4. Covenant (مُضاف — مُبرر: الميثاق نظام مستقل يحتاج Endpoints)

| Method | Path | Auth | الوصف |
|---|---|---|---|
| GET | `/covenant/current` | Bearer | الإصدار الحالي (عنوان + محتوى) |
| POST | `/covenant/accept` | Bearer | قبول صريح للإصدار الحالي |
| GET | `/covenant/me` | Bearer | سجل قبول المستخدم |

**POST /covenant/accept — Request:** `{ "versionId": "..." }` (يُتحقق أن الإصدار هو الحالي).
**Response 201:** `{ "covenantVersionId": "...", "versionNumber": "1.0", "acceptedAt": "..." }`.
**Errors:** `409 ALREADY_ACCEPTED`، `422 STALE_VERSION` (إصدار غير الحالي).

---

## 5. Identity Documents

| Method | Path | Auth | الوصف |
|---|---|---|---|
| POST | `/identity-documents` | Bearer | رفع إثبات هوية (multipart/form-data) |
| GET | `/identity-documents/status` | Bearer | حالة الهوية الحالية |
| GET | `/admin/identity-documents` | Admin | قائمة Pending |
| GET | `/admin/identity-documents/{id}` | Admin | تفاصيل + Signed URL قصير العمر لعرض المستند |
| POST | `/admin/identity-documents/{id}/approve` | Admin | اعتماد |
| POST | `/admin/identity-documents/{id}/reject` | Admin | رفض مع سبب |
| POST | `/admin/identity-documents/{id}/request-resubmission` | Admin | طلب إعادة رفع (مُضاف — مُبرر: حالة RequiresResubmission تحتاج مساراً) |

**POST /identity-documents — Form:** `documentType`, `file` (JPG/PNG/PDF ≤ 5MB).
**Response 201:** `{ "id": "...", "status": "Pending", "submittedAt": "..." }`.

> **أمان:** لا endpoint عام لعرض المستندات. Signed URL صالح 5 دقائق للإدارة فقط + Audit Log لكل عرض.

---

## 6. Subscriptions

| Method | Path | Auth | الوصف |
|---|---|---|---|
| GET | `/subscriptions/me` | Bearer | الاشتراك الحالي |
| GET | `/subscriptions/plans` | Bearer | الخطط المتاحة لنوع حساب المستخدم |
| GET | `/subscriptions/me/history` | Bearer | سجل الاشتراكات |
| GET | `/subscriptions/me/eligibility` | Bearer | هل يمكنه التجديد؟ + السبب |
| POST | `/subscriptions/renew` | Bearer | بدء تجديد (ينشئ PendingReview عبر الدفع) |

**GET /subscriptions/me/eligibility — Response:**
```json
{
  "canRenew": true,
  "reason": null,
  "currentSubscription": { "status": "Active", "endsAt": "..." },
  "availablePlanId": "...",
  "priceLYD": 20.00,
  "durationDays": 30
}
```

---

## 7. Payments

| Method | Path | Auth | الوصف |
|---|---|---|---|
| GET | `/payments/settings` | Bearer | بيانات حساب المنصة المصرفي |
| POST | `/payments/submit` | Bearer | إرسال بيانات التحويل + الإيصال |
| GET | `/payments/me` | Bearer | دفعات المستخدم |
| GET | `/admin/payments` | Admin | قائمة الدفعات (تصفية بالحالة) |
| GET | `/admin/payments/{id}` | Admin | تفاصيل دفعة + Signed URL للإيصال |
| POST | `/admin/payments/{id}/approve` | Admin | اعتماد + تفعيل/تمديد الاشتراك (Transaction) |
| POST | `/admin/payments/{id}/reject` | Admin | رفض مع سبب |
| POST | `/admin/payments/{id}/request-correction` | Admin | طلب تصحيح (مُضاف — مُبرر: حالة RequiresCorrection تحتاج مساراً) |

### 7.1 POST /payments/submit

**Headers:** `Idempotency-Key: {uuid}`
**Form:** `planId`, `bankName`, `senderAccountNumber`, `senderAccountName`, `transactionReference` (اختياري), `receiptFile`.

**Response 201:**
```json
{
  "id": "...",
  "planId": "...",
  "amountLYD": 20.00,
  "status": "PendingReview",
  "submittedAt": "..."
}
```

**Errors:** `409 DUPLICATE_SUBMISSION` (نفس Idempotency-Key)، `422 ALREADY_PENDING` (دفعة قيد المراجعة)، `422 PLAN_INACTIVE`.

> **قاعدة:** المبلغ يُحدد Server-side من الخطة. أي `amount` في الطلب يُتجاهل/يُرفض.

### 7.2 POST /admin/payments/{id}/approve

**Request:** `{ "note": "تم التحقق من وصول المبلغ." }` (اختياري)
**Response 200:** `{ "paymentId": "...", "status": "Approved", "subscription": { "startsAt": "...", "endsAt": "..." } }`
**Errors:** `409 ALREADY_REVIEWED` (منع الاعتماد المزدوج).

---

## 8. Contact Requests

| Method | Path | Auth | الوصف |
|---|---|---|---|
| POST | `/contact-requests` | Bearer (YoungMan + اشتراك Active) | إرسال طلب تواصل |
| GET | `/contact-requests/sent` | Bearer (YoungMan) | الطلبات المُرسلة |
| GET | `/contact-requests/received` | Bearer (Guardian) | الطلبات الواردة |
| GET | `/contact-requests/{id}` | Bearer (طرف) | تفاصيل طلب (حقول مسموحة حسب الطرف) |
| POST | `/contact-requests/{id}/accept` | Bearer (Guardian المستقبل) | قبول |
| POST | `/contact-requests/{id}/reject` | Bearer (Guardian المستقبل) | رفض (سبب اختياري) |
| POST | `/contact-requests/{id}/withdraw` | Bearer (YoungMan المُرسل) | سحب الطلب (مُضاف — مُبرر: إلغاء قبل الرد) |

### 8.1 POST /contact-requests

**Request:** `{ "receiverUserId": "...", "message": "طلب تواصل وفق ميثاق النهضة." }` (الرسالة اختيارية — OQ-17)
**Response 201:** `{ "id": "...", "status": "Pending", "sentAt": "..." }`
**Errors:**
- `422 SUBSCRIPTION_INACTIVE` — اشتراك غير Active
- `422 PROFILE_NOT_APPROVED` — ملف/هوية غير معتمد
- `409 DUPLICATE_PENDING` — طلب Pending قائم لنفس المستقبل
- `409 QUOTA_EXCEEDED` — تجاوز الحد الشهري
- `422 INVALID_RECEIVER` — المستقبل ليس ولي أمر معتمد

### 8.2 حقول الطلب حسب الطرف

| الحقل | الشاب (المُرسل) | ولي الأمر (المستقبل) |
|---|---|---|
| حالة الطلب + التواريخ | ✓ | ✓ |
| بيانات الشاب (الاسم؟ العمر؟ المدينة؟) | — | ✓ (محدودة — OQ-13) |
| بيانات ولي الأمر (المدينة؟) | ✓ (محدودة) | — |
| رقم هاتف أي طرف | ✗ | ✗ (لا يُكشف في V1) |

---

## 9. Notifications (مُضاف — مُبرر: نظام إشعارات يحتاج Endpoints)

| Method | Path | Auth | الوصف |
|---|---|---|---|
| GET | `/notifications` | Bearer | إشعارات المستخدم (غير المقروء أولاً) |
| GET | `/notifications/unread-count` | Bearer | عدد غير المقروء |
| POST | `/notifications/{id}/read` | Bearer | تعليم كمقروء |
| POST | `/notifications/read-all` | Bearer | تعليم الكل كمقروء |

---

## 10. Reports (مُضاف — مُبرر: جدول Reports يحتاج Endpoints)

| Method | Path | Auth | الوصف |
|---|---|---|---|
| POST | `/reports` | Bearer | إرسال بلاغ |
| GET | `/admin/reports` | Admin | قائمة البلاغات |
| POST | `/admin/reports/{id}/review` | Admin | مراجعة (ActionTaken / Dismissed) |

---

## 11. Admin

| Method | Path | Auth | الوصف |
|---|---|---|---|
| GET | `/admin/dashboard` | Admin | إحصائيات (مستخدمون، اشتراكات Active، دفعات Pending، طلبات Pending...) |
| GET | `/admin/users` | Admin | قائمة المستخدمين (تصفية: نوع/حالة/مدينة) |
| GET | `/admin/users/{id}` | Admin | تفاصيل مستخدم + ملفه + اشتراكه + سجله |
| POST | `/admin/users/{id}/suspend` | Admin | تعليق (سبب إلزامي) |
| POST | `/admin/users/{id}/activate` | Admin | إعادة تفعيل |
| POST | `/admin/users/{id}/ban` | Admin | حظر (مُضاف — مُبرر: حالة Banned تحتاج مساراً) |
| GET | `/admin/profiles/pending` | Admin | ملفات PendingReview |
| POST | `/admin/profiles/{id}/approve` | Admin | اعتماد ملف |
| POST | `/admin/profiles/{id}/reject` | Admin | رفض ملف (سبب إلزامي) |
| POST | `/admin/profiles/{id}/hide` | Admin | إخفاء ملف (مُضاف — مُبرر: حالة Hidden) |
| POST | `/admin/profiles/{id}/unhide` | Admin | إظهار ملف |
| GET | `/admin/subscriptions` | Admin | قائمة الاشتراكات |
| GET | `/admin/audit-logs` | Admin | سجل التدقيق (تصفية: فاعل/كيان/فترة) |
| GET | `/admin/settings` | Admin | الإعدادات العامة + بيانات المصرف |
| PUT | `/admin/settings` | Admin | تحديث الإعدادات |

### 11.1 Subscription Plans (Admin)

| Method | Path | Auth | الوصف |
|---|---|---|---|
| GET | `/admin/plans` | Admin | كل الخطط |
| POST | `/admin/plans` | Admin | إنشاء خطة |
| PUT | `/admin/plans/{id}` | Admin | تحديث خطة |
| PATCH | `/admin/plans/{id}/status` | Admin | تفعيل/إيقاف خطة |
| POST | `/admin/subscriptions/{id}/extend` | Admin | تمديد اشتراك (أيام + سبب) |
| POST | `/admin/subscriptions/{id}/cancel` | Admin | إلغاء اشتراك (سبب) |

### 11.2 GET /admin/dashboard — Response

```json
{
  "totalUsers": 150,
  "activeSubscriptions": 85,
  "pendingPayments": 7,
  "pendingIdentities": 12,
  "pendingProfiles": 5,
  "pendingContactRequests": 23,
  "pendingReports": 2,
  "revenueThisMonthLYD": 1700.00
}
```

---

## 12. Endpoints إضافية مُبررة (خارج القائمة الأصلية)

| Endpoint | السبب |
|---|---|
| POST /auth/change-password | مذكور نصاً دون مسار |
| POST /auth/forgot-password + /reset-password | استعادة كلمة المرور مذكورة نصاً |
| GET /covenant/current, POST /covenant/accept, GET /covenant/me | الميثاق نظام مستقل |
| POST /admin/identity-documents/{id}/request-resubmission | حالة RequiresResubmission |
| POST /admin/payments/{id}/request-correction | حالة RequiresCorrection |
| POST /contact-requests/{id}/withdraw | سحب الطلب قبل الرد |
| GET /contact-requests/{id} | تفاصيل طلب لطرفيه |
| /notifications/* | نظام الإشعارات |
| /reports + /admin/reports/* | جدول Reports |
| POST /admin/users/{id}/ban | حالة Banned |
| POST /admin/profiles/{id}/hide + /unhide | حالة Hidden |
| GET /admin/identity-documents/{id}, GET /admin/payments/{id} | عرض المستند/الإيصال عبر Signed URL |
| GET /health | فحص صحة للـ Deployment |

---

## 13. Rate Limiting (مقترح)

| المسار | الحد |
|---|---|
| POST /auth/login | 5 محاولات / 15 دقيقة / IP |
| POST /auth/register | 3 / ساعة / IP |
| POST /payments/submit | 5 / ساعة / مستخدم |
| POST /contact-requests | 10 / ساعة / مستخدم |
| رفع الملفات | 10 / ساعة / مستخدم |
| عام | 100 / دقيقة / IP |

---

## 14. ملاحظات أمنية

- كل Endpoints الإدارية: `[Authorize(Roles = "Admin")]` + Policy.
- كل Endpoints المحمية بالاشتراك: فحص `SubscriptionService.IsActive(userId)` في Backend.
- لا كشف بيانات مستخدمين آخرين في أي Response.
- Signed URLs قصيرة العمر للمستندات الحساسة + Audit Log.
- CORS: Origins محددة (لا `*`)، HTTPS فقط في الإنتاج.
