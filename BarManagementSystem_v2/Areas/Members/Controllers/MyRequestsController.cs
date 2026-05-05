using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace BarManagementSystem_v2.Areas.Members.Controllers
{
    [Authorize]
    public class MyRequestsController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض طلبات المتدرب السابقة
        public ActionResult Index()
        {
            if (Session["UserId"] == null) return RedirectToAction("LogOff", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var trainee = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (trainee == null) return RedirectToAction("LogOff", "Account");

            var requests = db.SupervisorChangeRequests
                .Include(r => r.NewSupervisor)
                .Where(r => r.TraineeId == trainee.Id)
                .OrderByDescending(r => r.RequestDate)
                .ToList();

            return View(requests);
        }

        // 2. شاشة تقديم الطلب (GET)
        public ActionResult CreateRequest(string type)
        {
            if (Session["UserId"] == null) return RedirectToAction("LogOff", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var trainee = db.GraduateApplications.Include(a => a.Supervisor).FirstOrDefault(a => a.UserId == userId);
            if (trainee == null) return RedirectToAction("LogOff", "Account");

            bool hasPending = db.SupervisorChangeRequests.Any(r => r.TraineeId == trainee.Id && r.Status.Contains("قيد المراجعة"));
            if (hasPending)
            {
                TempData["ErrorMessage"] = "لا يمكنك تقديم طلب جديد، لديك طلب قيد المراجعة حالياً.";
                return RedirectToAction("Index", "Dashboard");
            }

            var viewModel = new SupervisorRequestViewModel
            {
                TraineeId = trainee.Id,
                TraineeName = trainee.ArabicName,
                CurrentSupervisorName = trainee.Supervisor?.ArabicName ?? "لا يوجد",
                RequestType = type
            };

            return View(viewModel);
        }

        // 3. حفظ الطلب (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateRequest(SupervisorRequestViewModel viewModel)
        {
            if (Session["UserId"] == null) return RedirectToAction("LogOff", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var trainee = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (trainee == null || trainee.Id != viewModel.TraineeId) return new HttpStatusCodeResult(403);

            if (ModelState.IsValid)
            {
                var request = new SupervisorChangeRequest
                {
                    TraineeId = trainee.Id,
                    RequestType = viewModel.RequestType,
                    RequestDate = DateTime.Now,
                    OldSupervisorId = trainee.SupervisorId,
                    NewSupervisorId = (viewModel.RequestType == "نقل" || viewModel.RequestType == "استكمال") ? viewModel.NewSupervisorId : null,
                    CommitteeNotes = viewModel.Reason,
                    Status = "قيد المراجعة"
                };

                if (viewModel.OldSupervisorApprovalFile != null)
                    request.OldSupervisorApprovalPath = SaveFile(viewModel.OldSupervisorApprovalFile, trainee.Id);
                if (viewModel.NewSupervisorApprovalFile != null)
                    request.NewSupervisorApprovalPath = SaveFile(viewModel.NewSupervisorApprovalFile, trainee.Id);

                db.SupervisorChangeRequests.Add(request);
                db.SaveChanges();

                TempData["SuccessMessage"] = "تم إرسال طلبك بنجاح وهو الآن قيد المراجعة لدى الإدارة.";
                return RedirectToAction("Index", "Dashboard");
            }

            return View(viewModel);
        }

  
        // 💡 دالة التحقق من أهلية المحامي (تم إصلاح حقول التطابق)
        [HttpGet]
        public ActionResult CheckSupervisorEligibility(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                return Json(new { success = false, message = "يرجى إدخال رقم الهوية أو رقم النقابة للمحامي." }, JsonRequestBehavior.AllowGet);

            var practicingStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول");
            var activeTraineeStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب مقيد");

            if (practicingStatus == null || activeTraineeStatus == null)
                return Json(new { success = false, message = "خطأ في إعدادات النظام الداخلي." }, JsonRequestBehavior.AllowGet);

            // 💡 التعديل هنا: البحث باستخدام رقم الهوية أو MembershipId أو TraineeSerialNo
            var supervisor = db.GraduateApplications.FirstOrDefault(a =>
                a.NationalIdNumber == identifier ||
                a.MembershipId == identifier ||
                a.TraineeSerialNo == identifier);

            if (supervisor == null)
                return Json(new { success = false, message = "لم يتم العثور على محامي مسجل بهذا الرقم." }, JsonRequestBehavior.AllowGet);

            if (supervisor.ApplicationStatusId != practicingStatus.Id)
                return Json(new { success = false, message = $"المحامي المذكور ({supervisor.ArabicName}) ليس في حالة (محامي مزاول)." }, JsonRequestBehavior.AllowGet);

            var fiveYearsAgo = DateTime.Now.AddYears(-5);
            if (supervisor.PracticeStartDate == null || supervisor.PracticeStartDate > fiveYearsAgo)
            {
                return Json(new { success = false, message = $"المحامي المذكور ({supervisor.ArabicName}) غير معتمد للتدريب. (مزاول منذ أقل من 5 سنوات)." }, JsonRequestBehavior.AllowGet);
            }

            // فحص الاستيعاب (أقل من 2 متدربين)
            int count = db.GraduateApplications.Count(a => a.SupervisorId == supervisor.Id && a.ApplicationStatusId == activeTraineeStatus.Id);

            if (count >= 2)
            {
                return Json(new
                {
                    success = false,
                    message = $"عذراً، المحامي ({supervisor.ArabicName}) لا يمكنه استقبال متدربين جدد حالياً لوجود {count} متدربين على اسمه."
                }, JsonRequestBehavior.AllowGet);
            }

            return Json(new { success = true, id = supervisor.Id, name = supervisor.ArabicName, message = $"تم التحقق بنجاح: المحامي ({supervisor.ArabicName}) معتمد ويحق له الإشراف." }, JsonRequestBehavior.AllowGet);
        }

        private string SaveFile(HttpPostedFileBase file, int traineeId)
        {
            if (file == null || file.ContentLength == 0) return null;
            var directoryPath = Server.MapPath($"~/Uploads/SupervisorRequests/{traineeId}");
            if (!Directory.Exists(directoryPath)) Directory.CreateDirectory(directoryPath);
            var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
            var path = Path.Combine(directoryPath, fileName);
            file.SaveAs(path);
            return $"/Uploads/SupervisorRequests/{traineeId}/{fileName}";
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}