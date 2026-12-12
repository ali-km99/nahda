# خطة التنفيذ — IMPLEMENTATION-PLAN

> **الحالة:** المرحلة 1 — تأسيس Backend قيد التحقق التشغيلي بعد التحويل إلى .NET 8؛ المرحلة 2 — مصادقة قيد التنفيذ، أضيفت نقاط التسجيل/الدخول/التجديد/الخروج وملخص المستخدم واختبارات تكامل API/SQLite، وكلها تنتظر التشغيل على جهاز مزود بـ .NET SDK.
> **النسخة:** 0.1
> **التاريخ:** 2026-12-11
> **قاعدة ملزمة:** لا انتقال لمرحلة تالية حتى تنجح اختبارات المرحلة الحالية.

---

## 1. المنهجية

- تنفيذ مرحلي (0 → 9) بالترتيب.
- كل مرحلة: مخرجات + معايير خروج (Exit Criteria) + اختبارات.
- لا كود قبل اعتماد المرحلة 0.
- توثيق محدث مع كل مرحلة.
- أي نقطة تؤثر في DB أو Business Logic → توقف وعرض على صاحب القرار.

---

## 2. المرحلة 0: التحليل والتخطيط ✅ (اعتمدت التوصيات 2026-12-11)

| البند | الحالة |
|---|---|
| تحليل المتطلبات | ✅ REQUIREMENTS.md |
| تحديد التعارضات | ✅ REQUIREMENTS §8 |
| توثيق الافتراضات | ✅ REQUIREMENTS §7 |
| ERD | ✅ ERD.md |
| Entities + Enums | ✅ DATABASE-DESIGN.md |
| العلاقات والقيود والفهارس | ✅ DATABASE-DESIGN.md |
| API Contracts | ✅ API-DESIGN.md |
| المعمارية | ✅ ARCHITECTURE.md |
| خطة الاختبارات | ✅ هذا المستند §12 |
| القرارات المفتوحة | ✅ OPEN-QUESTIONS.md |

**Exit Criteria:** اعتماد كل المستندات + حسم OPEN-QUESTIONS.

---

## 3. المرحلة 1: تأسيس Backend — قيد التنفيذ

| المهمة | الحالة الحالية |
|---|---|
| إنشاء Solution + المشاريع | بدأ — `backend/Nahda.sln` والمشاريع الأساسية موجودة |
| إعداد EF Core + SQL Server | بدأ — DbContext وكيانات/قيود أساسية أُضيفت |
| Identity + JWT + DI + Middleware | أساس Identity/JWT/Rate limiting/Forwarded Headers موجود؛ يحتاج اختبار وتشغيل |
| Swagger + Health | مهيأ في API؛ يحتاج تشغيل فعلي |
| أول Migration | أنشأها المستخدم محلياً باسم `20261212135450_InitialCreate` باستخدام EF Core 10؛ الملفات ليست ضمن هذا الـcheckout، ويجب التحقق من توافقها بعد التحويل إلى EF Core 8 |
| اختبارات النموذج ورقم الهاتف | أكد المستخدم نجاح 18 اختباراً على .NET 8 قبل إضافة تغطية المصادقة الأخيرة |
| اختبارات التسجيل/كلمة المرور/Controller | أُضيفت الآن؛ تنتظر `dotnet test` على جهاز المستخدم |
| تشغيل API وHealth على .NET 8 | لم يُؤكد بعد؛ تشغيل `/health` سابقاً كان على بيئة .NET 10 |

**Exit Criteria:** التطبيق يعمل، Swagger يعرض، Migration تُطبق على DB فارغة، Health Check يعمل، والاختبارات ناجحة. لا تبدأ المرحلة 2 قبل تحقق ذلك.

**حاجز التحقق الحالي:** لا يتوفر `dotnet` SDK أو SQL Server/Docker في بيئة العمل هذه. أبلغ المستخدم أن الاختبارات نجحت محلياً بعد التحويل إلى .NET 8؛ لكن ملفات Migration التي أنشأها لم تُدرج في هذا الـcheckout، كما لم يُؤكد تشغيل API/Health أو تطبيق/فحص Migration باستخدام EF Core 8. لا تُعتبر المرحلة 1 مكتملة حتى تأكيد هذه النقاط محلياً. أضيفت تغطية API للمصادقة على SQLite in-memory في `backend/Nahda.Tests/AuthenticationApiIntegrationTests.cs`؛ شغّل `dotnet test backend/Nahda.sln` محلياً. **تنبيه دعم:** انتهى دعم .NET 8 في 10 نوفمبر 2026؛ أبقينا حزم 8.x على آخر patch متاح (8.0.34) حسب اختيار المستخدم، لكن يلزم التخطيط للترقية إلى إصدار مدعوم.

---

## 4. المرحلة 2: Authentication وAuthorization

| المهمة | المخرجات |
|---|---|
| تطبيع والتحقق من رقم الهاتف الليبي | `LibyanMobileNumber` في Domain؛ أكد المستخدم نجاح 18 اختباراً تشمل صيغ E.164 والمحلي والأرقام العربية |
| Register / Login / Refresh / Logout / Me | أُضيفت `AuthController` و`AuthenticationService` مع تدوير Refresh Token؛ اختبارات API تكاملية مضافة وتنتظر التشغيل |
| منع تكرار الهاتف | Unique Constraint + username canonical + استجابة تسجيل 202 عامة موحدة وفق OQ-02 |
| الأدوار + Policies | إنشاء دور الحساب وإسناد YoungMan/Guardian في التسجيل؛ سياسات API قائمة. ما زال الاختبار التشغيلي مطلوباً |
| حماية Endpoints | Auth endpoints محددة بمعدلات تسجيل/دخول؛ `/logout` و`/me` يتطلبان JWT |
| اختبارات المصادقة | `AuthenticationApiIntegrationTests.cs`: HTTP + Identity/EF Core على SQLite في الذاكرة؛ تغطي استجابة التسجيل الموحدة، التطبيع، login/Me، خصائص Cookie، تدوير refresh ومنع replay وlogout وحفظ hash فقط. لم تُشغّل بعد، ولا تغطي مزود SQL Server أو سباقات التزامن |

**Exit Criteria:** كل اختبارات Auth + Authorization ناجحة.

---

## 5. المرحلة 3: الملفات الشخصية والميثاق

| المهمة | المخرجات |
|---|---|
| ملف الشاب + ملف ولي الأمر | ProfileService |
| إدارة المدن | Cities (Seed + Admin CRUD إن لزم) |
| قبول الميثاق (إصدارات) | CovenantService |
| إرسال الملف للمراجعة | Submit Flow |
| مراجعة الإدارة | Admin Approve/Reject |

**Exit Criteria:** دورة حياة الملف كاملة + اختبارات.

---

## 6. المرحلة 4: توثيق الهوية

| المهمة | المخرجات |
|---|---|
| رفع المستندات (تخزين خاص) | IdentityService + IFileStorage |
| مراجعة إدارية + Signed URL | Admin Review |
| قبول/رفض/طلب إعادة | Status Transitions |
| إشعارات الحالة | Notifications |

**Exit Criteria:** لا وصول عام للمستندات + اختبارات أمان.

---

## 7. المرحلة 5: الاشتراكات والمدفوعات ⭐ (الأهم)

| المهمة | المخرجات |
|---|---|
| إدارة الخطط | Plans CRUD (Admin) |
| بيانات التحويل + رفع الإيصال | PaymentService + Idempotency |
| مراجعة الإدارة + اعتماد/رفض | Transaction كاملة |
| تفعيل الاشتراك + التجديد | SubscriptionService |
| انتهاء الاشتراك + تعليق الخدمات | Hosted Service + Guard |
| اختبارات مالية شاملة | Payment + Lifecycle Tests |

**Exit Criteria:** منع الاعتماد المزدوج + منع التداخل + التجديد من EndsAt — كلها مُختبرة.

---

## 8. المرحلة 6: الاستعراض وطلبات التواصل

| المهمة | المخرجات |
|---|---|
| عرض الأسر + الفلاتر | DiscoveryService (شروط الظهور الخمسة) |
| إرسال الطلبات + الحصة | ContactService + Concurrency Guard |
| قبول/رفض الطلبات | Response Flow |
| اختبارات الحصة المتزامنة | Concurrency Tests |

**Exit Criteria:** الحصة لا تُتجاوز حتى مع طلبات متزامنة.

---

## 9. المرحلة 7: لوحة الإدارة

| المهمة | المخرجات |
|---|---|
| Dashboard + المستخدمون | Admin Services |
| الملفات + الهويات + المدفوعات | Review Queues |
| الاشتراكات + الخطط + البلاغات | Management |
| الإعدادات + Audit Logs | Settings + Logs |

**Exit Criteria:** كل عمليات الإدارة تعمل + Audit لكل إجراء.

---

## 10. المرحلة 8: Frontend Integration

| المهمة | المخرجات |
|---|---|
| بناء الواجهات (شاب/ولي أمر/إدارة) | Vue 3 Modules |
| ربط API + إدارة الحالة | Pinia Stores + Axios |
| حماية Routes + معالجة الأخطاء | Guards + Interceptors |
| RTL + Responsive | كامل |
| اختبارات E2E أساسية | Playwright (اختياري V1) |

**Exit Criteria:** تدفقات كاملة من التسجيل حتى طلب التواصل تعمل.

---

## 11. المرحلة 9: الاختبارات والإطلاق

| المهمة | المخرجات |
|---|---|
| Unit + Integration Tests | تغطية العمليات المالية والصلاحيات |
| Security Tests | Brute Force، وصول غير مصرح، كشف بيانات |
| Subscription Lifecycle Tests | انتهاء + تجديد + منع وصول |
| Deployment | إنتاج + Backup + Monitoring |

**Exit Criteria:** كل الاختبارات ناجحة + Checklist إطلاق مكتمل.

---

## 12. خطة الاختبارات (Test Plan)

### 12.1 Unit Tests (Nahda.Tests/UnitTests)

| المجال | حالات |
|---|---|
| PhoneNumber Validator | صيغ ليبية صحيحة/خاطئة، تطبيع |
| Password Policy | طول/تعقيد |
| Subscription Logic | تمديد من EndsAt، انتهاء، تداخل |
| Contact Quota | حد، تجاوز، نافذة 30 يوم |
| Profile Visibility | الشروط الخمسة |
| Payment Amount | Server-side فقط |

### 12.2 Integration Tests (Testcontainers — SQL Server)

| المجال | حالات |
|---|---|
| Auth Flow | Register → Login → Refresh → Logout |
| Duplicate Phone | نفس استجابة 202 العامة للرقم الجديد وفق OQ-02 |
| Payment Approval | Transaction كاملة + منع مزدوج |
| Subscription Lifecycle | Active → Expired → Renew |
| Contact Concurrency | طلبات متزامنة لا تتجاوز الحصة |
| Identity Flow | Upload → Approve/Reject → Resubmit |
| Profile Flow | Submit → Approve/Reject → Hide/Unhide |

### 12.3 Authorization Tests

| الحالة | المتوقع |
|---|---|
| YoungMan يحاول Admin Endpoint | 403 |
| Guardian يحاول تصفح الأسر | 403 |
| اشتراك منتهٍ يحاول إرسال طلب | 422 |
| مستخدم يحاول عرض مستند مستخدم آخر | 403/404 |
| غير مصادق يحاول أي Endpoint محمي | 401 |

### 12.4 Security Tests

- Brute Force → 429 + Lockout.
- رفع ملف خبيث (نوع/حجم) → 400.
- وصول مباشر لمستند (بدون Signed URL) → 404.
- CORS غير مصرح → مرفوض.
- لا كشف بيانات مستخدمين آخرين في Responses.

### 12.5 أدوات

- xUnit + FluentAssertions + NSubstitute (Unit).
- Testcontainers + WebApplicationFactory (Integration).
- Swagger UI للتحقق اليدوي.

---

## 13. المخاطر

| الخطر | الأثر | التخفيف |
|---|---|---|
| تجاوز الحصة مع التزامن | طلبات زائدة | Transaction + Lock + اختبار Concurrency |
| اعتماد دفع مزدوج | اشتراك مكرر | Idempotency + Status Check داخل Transaction |
| كشف مستندات هوية | كارثة خصوصية | تخزين خاص + Signed URL + Audit |
| كشف بيانات مستخدمين | انتهاك خصوصية | DTOs مقيدة + اختبارات |
| تغيير متطلبات لاحقاً | إعادة بناء | المرحلة 0 + OPEN-QUESTIONS قبل الكود |

---

## 14. الجدول الزمني التقديري

| المرحلة | التقدير |
|---|---|
| 0 — التخطيط | أسبوع (مع المراجعة) |
| 1 — تأسيس Backend | أسبوع |
| 2 — Auth | أسبوع |
| 3 — الملفات + الميثاق | أسبوعان |
| 4 — الهوية | أسبوع |
| 5 — الاشتراكات + المدفوعات | أسبوعان |
| 6 — الاستعراض + التواصل | أسبوعان |
| 7 — لوحة الإدارة | أسبوعان |
| 8 — Frontend | 3–4 أسابيع |
| 9 — اختبارات + إطلاق | أسبوعان |

> التقديرات أولية وتُحدّث بعد اعتماد المرحلة 0.
