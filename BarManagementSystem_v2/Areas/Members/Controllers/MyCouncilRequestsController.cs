using BarManagementSystem_v2.Models;
using System;
using System.IO;
using System.Linq;
using System.Data.Entity;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Members.Controllers
{
    [Authorize]
    public class MyCouncilRequestsController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==========================================
        // 1. عرض طلبات المحامي السابقة وحالتها
        // ==========================================
        public ActionResult Index()
        {
            if (Session["UserId"] == null) return RedirectToAction("Login", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var lawyer = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (lawyer == null) return RedirectToAction("Login", "Account");

            // جلب طلبات المحامي فقط، التي مصدرها البوابة
            var myRequests = db.AgendaItems
                .Include(a => a.CouncilSession)
                .Where(a => a.RequesterLawyerId == lawyer.Id && a.Source == "بوابة المحامين")
                .OrderByDescending(a => a.Id)
                .ToList();

            return View(myRequests);
        }

        // ==========================================
        // 2. شاشة تقديم طلب جديد للمجلس (GET)
        // ==========================================
        [HttpGet]
        public ActionResult Create()
        {
            if (Session["UserId"] == null) return RedirectToAction("Login", "Account");
            return View(new AgendaItem());
        }

        // ==========================================
        // 3. حفظ الطلب وإرساله لأمانة السر (POST)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(AgendaItem model, HttpPostedFileBase RequestAttachment)
        {
            if (Session["UserId"] == null) return RedirectToAction("Login", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var lawyer = db.GraduateApplications.FirstOrDefault(a => a.UserId == userId);
            if (lawyer == null) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // إعداد البيانات الافتراضية للطلب الجديد
                        model.RequesterLawyerId = lawyer.Id;
                        model.Source = "بوابة المحامين";
                        model.CreatedByUserId = userId.ToString();

                        // يبدأ الطلب كغير موافق للعرض، وبدون جلسة، وبدون قرار
                        model.IsApprovedForAgenda = false;
                        model.IsVisibleToRequester = false;
                        model.CouncilSessionId = null;
                        model.ExecutionStatus = "قيد المراجعة"; // حالة مبدئية

                        db.AgendaItems.Add(model);
                        db.SaveChanges(); // لحفظ الطلب وتوليد ID

                        // معالجة المرفقات (إن وجدت)
                        if (RequestAttachment != null && RequestAttachment.ContentLength > 0)
                        {
                            string uploadDir = Server.MapPath("~/Uploads/CouncilRequests/" + lawyer.NationalIdNumber);
                            if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                            string ext = Path.GetExtension(RequestAttachment.FileName);
                            string uniqueFileName = $"Req_{model.Id}_{Guid.NewGuid():N}{ext}";
                            string savePath = Path.Combine(uploadDir, uniqueFileName);

                            RequestAttachment.SaveAs(savePath);

                            db.AgendaAttachments.Add(new AgendaAttachment
                            {
                                AgendaItemId = model.Id,
                                FileName = RequestAttachment.FileName, // الاسم الأصلي
                                FilePath = $"/Uploads/CouncilRequests/{lawyer.NationalIdNumber}/{uniqueFileName}",
                                UploadedBy = lawyer.ArabicName
                            });
                            db.SaveChanges();
                        }

                        transaction.Commit();
                        TempData["SuccessMessage"] = "تم إرسال طلبك إلى أمانة السر بنجاح. سيتم إشعارك فور إدراجه أو صدور قرار بشأنه.";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["ErrorMessage"] = "حدث خطأ أثناء إرسال الطلب: " + ex.Message;
                    }
                }
            }
            return View(model);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}