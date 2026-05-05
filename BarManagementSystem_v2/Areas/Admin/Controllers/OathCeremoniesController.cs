using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class OathCeremoniesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // =================================================================
        // 1. عرض قائمة الجلسات
        // =================================================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            var ceremonies = db.OathCeremonies
                .OrderByDescending(c => c.Status == "مجدولة")
                .ThenByDescending(c => c.CeremonyDate)
                .ToList();

            return View(ceremonies);
        }

        // =================================================================
        // 2. إنشاء جلسة جديدة
        // =================================================================
        [HttpGet]
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            return View(new OathCeremony { CeremonyDate = DateTime.Now.AddDays(7), Status = "مجدولة" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(OathCeremony ceremony)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                db.OathCeremonies.Add(ceremony);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم إنشاء جلسة حلف اليمين بنجاح. يمكنك الآن تنسيب الخريجين إليها.";
                return RedirectToAction("Manage", new { id = ceremony.Id });
            }
            return View(ceremony);
        }

        // =================================================================
        // 3. إدارة الجلسة (تنسيب الخريجين والطباعة)
        // =================================================================
        [HttpGet]
        public ActionResult Manage(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var ceremony = db.OathCeremonies
                .Include(c => c.OathRequests.Select(r => r.Trainee))
                .FirstOrDefault(c => c.Id == id);

            if (ceremony == null) return HttpNotFound();

            var eligibleRequests = db.OathRequests
                .Include(r => r.Trainee)
                .Include(r => r.PaymentVoucher)
                .Where(r => r.OathCeremonyId == null && r.Status != "مرفوض" && r.Status != "مكتمل" && r.PaymentVoucher != null && r.PaymentVoucher.Status == "مسدد")
                .ToList();

            ViewBag.EligibleRequests = eligibleRequests;
            return View(ceremony);
        }

        // =================================================================
        // 4. إضافة خريجين للجلسة
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignTrainees(int ceremonyId, int[] selectedRequests)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return Json(new { success = false, message = "لا تملك صلاحية." });

            if (selectedRequests != null && selectedRequests.Length > 0)
            {
                var requestsToUpdate = db.OathRequests.Where(r => selectedRequests.Contains(r.Id)).ToList();
                foreach (var req in requestsToUpdate)
                {
                    req.OathCeremonyId = ceremonyId;
                    req.Status = "مجدول لأداء اليمين";
                }
                db.SaveChanges();
                TempData["SweetSuccess"] = $"تم تنسيب ({selectedRequests.Length}) خريج للجلسة بنجاح.";
            }
            return RedirectToAction("Manage", new { id = ceremonyId });
        }

        // =================================================================
        // 5. إزالة خريج من الجلسة
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveTrainee(int requestId, int ceremonyId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return Json(new { success = false });

            var request = db.OathRequests.Find(requestId);
            if (request != null)
            {
                request.OathCeremonyId = null;
                request.Status = "بانتظار تحديد موعد";
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم إزالة الخريج من هذه الجلسة وإعادته لقائمة الانتظار.";
            }
            return RedirectToAction("Manage", new { id = ceremonyId });
        }

        // =================================================================
        // 6. 💡 السحر الأخير: اعتماد الجلسة وتخريج المحامين (تم التصحيح) 💡
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CloseCeremony(int ceremonyId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            var ceremony = db.OathCeremonies.Include(c => c.OathRequests.Select(r => r.Trainee)).FirstOrDefault(c => c.Id == ceremonyId);
            if (ceremony == null || ceremony.Status == "مكتملة") return HttpNotFound();

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var advocateStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول");
                    if (advocateStatus == null) throw new Exception("حالة 'محامي مزاول' غير معرفة في النظام.");

                    // 💡 التعديل هنا: استخراج أعلى رقم مزاولة من حقل MembershipId بدلاً من TraineeSerialNo
                    var lastAdvocates = db.GraduateApplications
                        .Where(a => a.ApplicationStatusId == advocateStatus.Id && a.MembershipId != null)
                        .Select(a => a.MembershipId).ToList();

                    int maxNumber = 1000; // بداية الترقيم إذا كان النظام فارغاً
                    foreach (var no in lastAdvocates)
                    {
                        if (int.TryParse(no, out int num) && num > maxNumber) maxNumber = num;
                    }

                    // تحديث بيانات كل محامي في الجلسة
                    foreach (var req in ceremony.OathRequests)
                    {
                        req.Status = "مكتمل"; // إنهاء الطلب

                        var trainee = req.Trainee;
                        trainee.ApplicationStatusId = advocateStatus.Id; // أصبح محامياً!
                        trainee.PracticeStartDate = ceremony.CeremonyDate; // تاريخ المزاولة هو تاريخ الجلسة

                        maxNumber++;

                        // 💡 التعديل الجوهري: حفظ الرقم الجديد في حقل العضوية الدائم
                        trainee.MembershipId = maxNumber.ToString();

                        // نترك TraineeSerialNo القديم كما هو للحفاظ على تاريخ القيد كمتدرب

                        db.Entry(trainee).State = EntityState.Modified;
                    }

                    ceremony.Status = "مكتملة"; // إغلاق الجلسة
                    db.SaveChanges();
                    transaction.Commit();

                    AuditService.LogAction("Close Oath Ceremony", "OathCeremonies", $"تم إغلاق جلسة حلف اليمين ({ceremony.Title}) وتخريج {ceremony.OathRequests.Count} محامياً.");
                    TempData["SweetSuccess"] = $"🎉 تهانينا! تم إغلاق الجلسة وتحويل ({ceremony.OathRequests.Count}) متدرب إلى سجل المحامين المزاولين ومنحهم أرقام مزاولة دائمة.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["SweetError"] = "حدث خطأ أثناء التخريج: " + ex.Message;
                }
            }

            return RedirectToAction("Manage", new { id = ceremonyId });
        }

        // =================================================================
        // 7. طباعة كشف الحضور والتوقيع للجلسة
        // =================================================================
        [HttpGet]
        public ActionResult PrintAttendanceSheet(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var ceremony = db.OathCeremonies
                .Include(c => c.OathRequests.Select(r => r.Trainee))
                .FirstOrDefault(c => c.Id == id);

            if (ceremony == null) return HttpNotFound();

            return View(ceremony);
        }

        // =================================================================
        // 8. طباعة نصوص القسم (ورقة لكل محامي)
        // =================================================================
        [HttpGet]
        public ActionResult PrintOathText(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var ceremony = db.OathCeremonies
                .Include(c => c.OathRequests.Select(r => r.Trainee))
                .FirstOrDefault(c => c.Id == id);

            if (ceremony == null) return HttpNotFound();

            return View(ceremony);
        }

        // =================================================================
        // 🛠️ 9. دالة التصحيح (Data Patch) - تُشغل لمرة واحدة فقط لتنظيف الداتابيز
        // =================================================================
        [HttpGet]
        public ActionResult PatchMembershipData()
        {
            if (!PermissionHelper.HasPermission("System_Admin"))
                return Content("عذراً، هذه الدالة مخصصة لمدير النظام فقط.", "text/html; charset=utf-8");

            // جلب المحامين المزاولين الذين لديهم رقم في حقل المتدرب ولكن حقل العضوية فارغ
            var lawyersToFix = db.GraduateApplications
                .Where(g => g.ApplicationStatus.Name == "محامي مزاول"
                         && g.MembershipId == null
                         && g.TraineeSerialNo != null)
                .ToList();

            int count = 0;
            foreach (var lawyer in lawyersToFix)
            {
                // التأكد أن الرقم هو رقم فعلي وليس نصاً يبدأ بـ T- (التي كنا نستخدمها للمتدربين الجدد)
                if (int.TryParse(lawyer.TraineeSerialNo, out _))
                {
                    // نقل الرقم إلى حقله الصحيح
                    lawyer.MembershipId = lawyer.TraineeSerialNo;
                    count++;
                }
            }

            if (count > 0)
            {
                db.SaveChanges();
            }

            return Content($"<h2 style='direction:rtl; font-family:tahoma; padding:20px; color:green;'>✅ تمت عملية التنظيف بنجاح! تم نقل وتصحيح ({count}) سجل للمحامين المزاولين، وتم وضع الأرقام في حقل MembershipId.</h2>", "text/html; charset=utf-8");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}