using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using System.IO;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class OathRequestsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

 
        // =================================================================
        // 1. عرض قائمة الطلبات (للتدقيق الإداري للطلبات المرفوعة من المتدربين)
        // =================================================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            // 💡 التعديل هنا: سحب جميع الطلبات أولاً لضمان عدم ضياع أي طلب
            var allRequests = db.OathRequests
                .Include(r => r.Trainee)
                .Include(r => r.PaymentVoucher)
                .ToList();

            // 💡 ثم الترتيب الذكي في الذاكرة (Memory) بناءً على الأولوية
            var sortedRequests = allRequests
                .OrderBy(r => r.Status == "بانتظار تدقيق النقابة" ? 0 :
                              r.Status == "بانتظار الدفع" ? 1 :
                              r.Status == "مجدول لأداء اليمين" ? 2 :
                              r.Status == "مرفوض" ? 3 : 4) // أي حالة أخرى (مثل مكتمل) تكون في الأسفل
                .ThenByDescending(r => r.RequestDate)
                .ToList();

            return View(sortedRequests);
        }

        // =================================================================
        // 2. واجهة تقديم الطلب (من طرف الموظف نيابة عن المتدرب) - GET
        // =================================================================
        [HttpGet]
        public ActionResult Create(int? traineeId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (traineeId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var trainee = db.GraduateApplications.Find(traineeId);
            if (trainee == null) return HttpNotFound();

            // منع تكرار تقديم الطلب
            bool hasPendingRequest = db.OathRequests.Any(r => r.GraduateApplicationId == traineeId && r.Status != "مرفوض" && r.Status != "مكتمل");
            if (hasPendingRequest)
            {
                TempData["SweetError"] = "يوجد طلب أداء يمين قيد الإجراء لهذا المتدرب بالفعل.";
                return RedirectToAction("Details", "GraduateApplications", new { id = traineeId });
            }

            var viewModel = new OathRequestViewModel
            {
                TraineeId = trainee.Id,
                TraineeName = trainee.ArabicName,
                NationalIdNumber = trainee.NationalIdNumber
            };

            return View(viewModel);
        }

        // =================================================================
        // 3. معالجة حفظ الطلب (من طرف الموظف) - POST
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(OathRequestViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                var trainee = db.GraduateApplications.Find(viewModel.TraineeId);
                if (trainee == null) return HttpNotFound();

                // بما أن الموظف هو من يرفع الطلب، نعتبره "معتمداً" ونتوجه للدفع مباشرة
                var request = new OathRequest
                {
                    GraduateApplicationId = viewModel.TraineeId,
                    RequestDate = DateTime.Now,
                    Status = "بانتظار الدفع", // 💡 تم تخطي مرحلة "بانتظار تدقيق النقابة"
                    CommitteeNotes = viewModel.Notes ?? "تم تقديم الأوراق واعتمادها من قبل الإدارة مباشرة."
                };

                // حفظ الملفات المرفوعة
                request.CompletionFormPath = SaveFile(viewModel.CompletionFormFile, trainee.Id, "CompletionForm");
                request.SupervisorCertificatePath = SaveFile(viewModel.SupervisorCertificateFile, trainee.Id, "SupervisorCert");

                db.OathRequests.Add(request);

                // ترقية حالة المتدرب ليكون جاهزاً للدفع
                var paymentStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "بانتظار دفع رسوم اليمين" || s.Name.Contains("بانتظار دفع"));
                if (paymentStatus != null)
                {
                    trainee.ApplicationStatusId = paymentStatus.Id;
                    db.Entry(trainee).State = EntityState.Modified;
                }

                try
                {
                    db.SaveChanges();
                    AuditService.LogAction("Create Oath Request", "OathRequests", $"تم تقديم طلب أداء يمين واعتماده إدارياً للمتدرب {trainee.ArabicName}");

                    TempData["SweetSuccess"] = "تم رفع الأوراق واعتمادها بنجاح. سيتم تحويلك الآن لتوليد القسيمة المالية الشاملة للمتدرب.";

                    // 💡 السحر: توجيه الموظف فوراً لشاشة "القسيمة الذكية" التي تحسب الرسوم والتجديدات المتأخرة
                    return RedirectToAction("Create", "PaymentVouchers", new { area = "Admin", id = trainee.Id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "حدث خطأ أثناء الحفظ: " + ex.Message);
                }
            }

            // إعادة تحميل اسم المتدرب في حال فشل الـ Validation
            var originalTrainee = db.GraduateApplications.Find(viewModel.TraineeId);
            viewModel.TraineeName = originalTrainee?.ArabicName ?? viewModel.TraineeName;
            return View(viewModel);
        }

        // =================================================================
        // 4. اعتماد الطلب (المرفوع من المتدرب نفسه)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(int id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            var request = db.OathRequests.Include(r => r.Trainee).FirstOrDefault(r => r.Id == id);
            if (request == null) return HttpNotFound();

            if (request.Status != "بانتظار تدقيق النقابة")
            {
                TempData["SweetError"] = "هذا الطلب تم تدقيقه مسبقاً.";
                return RedirectToAction("Index");
            }

            request.Status = "بانتظار الدفع";

            var paymentStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "بانتظار دفع رسوم اليمين" || s.Name.Contains("بانتظار دفع"));
            if (paymentStatus != null) request.Trainee.ApplicationStatusId = paymentStatus.Id;

            db.SaveChanges();
            AuditService.LogAction("Approve Oath Request", "OathRequests", $"تم اعتماد مرفقات طلب اليمين للمتدرب {request.Trainee.ArabicName} وتحويله للمالية.");

            TempData["SweetSuccess"] = "تم اعتماد الأوراق المرفوعة بنجاح! سيتم تحويلك الآن لتوليد القسيمة المالية الشاملة للمتدرب.";

            return RedirectToAction("Create", "PaymentVouchers", new { area = "Admin", id = request.GraduateApplicationId });
        }

        // =================================================================
        // 5. رفض الطلب (وإعادته للمتدرب)
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reject(int id, string committeeNotes)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            var request = db.OathRequests.Include(r => r.Trainee).FirstOrDefault(r => r.Id == id);
            if (request == null) return HttpNotFound();

            request.Status = "مرفوض";
            request.CommitteeNotes = committeeNotes;

            var activeStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب مقيد");
            if (activeStatus != null) request.Trainee.ApplicationStatusId = activeStatus.Id;

            db.SaveChanges();
            AuditService.LogAction("Reject Oath Request", "OathRequests", $"تم رفض طلب اليمين للمتدرب {request.Trainee.ArabicName}. السبب: {committeeNotes}");

            TempData["SweetSuccess"] = "تم رفض الطلب وإرسال الملاحظات للمتدرب لعمل التعديلات اللازمة وإعادة الرفع.";
            return RedirectToAction("Index");
        }

        // =================================================================
        // 6. دالة مساعدة لحفظ الملفات
        // =================================================================
        private string SaveFile(HttpPostedFileBase file, int traineeId, string documentType)
        {
            if (file == null || file.ContentLength == 0) return null;

            var directoryPath = Server.MapPath($"~/Uploads/Trainees/{traineeId}/OathForms");
            if (!Directory.Exists(directoryPath)) Directory.CreateDirectory(directoryPath);

            var fileName = $"{documentType}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var path = Path.Combine(directoryPath, fileName);
            file.SaveAs(path);

            return $"/Uploads/Trainees/{traineeId}/OathForms/{fileName}";
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}