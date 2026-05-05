using BarManagementSystem_v2.Models;
using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using BarManagementSystem_v2.Helpers;
using System.Data.Entity;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class LawyerArchiveController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // 💡 تمرير lawyerId (رقم المحامي/المتدرب) لفتح أرشيفه الخاص
        public ActionResult Index(int lawyerId)
        {
            if (!PermissionHelper.HasPermission("Advocates_View") && !PermissionHelper.HasPermission("Trainees_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var lawyer = db.GraduateApplications.Find(lawyerId);
            if (lawyer == null) return HttpNotFound();

            // جلب المرفقات الخاصة بهذا المحامي/المتدرب
            var documents = db.Attachments
                .Include(a => a.AttachmentType)
                .Where(a => a.GraduateApplicationId == lawyerId)
                .OrderByDescending(a => a.Id)
                .ToList();

            ViewBag.LawyerName = lawyer.ArabicName;
            ViewBag.LawyerId = lawyer.Id;
            ViewBag.AttachmentTypes = new SelectList(db.AttachmentTypes, "Id", "Name");

            return View(documents);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadDocument(int lawyerId, int attachmentTypeId, HttpPostedFileBase file)
        {
            if (file != null && file.ContentLength > 0)
            {
                string uploadPath = Server.MapPath("~/Content/Uploads/Attachments/");
                if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                var fileName = $"Lawyer_{lawyerId}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var physicalPath = Path.Combine(uploadPath, fileName);
                file.SaveAs(physicalPath);

                var attachment = new Attachment
                {
                    GraduateApplicationId = lawyerId,
                    AttachmentTypeId = attachmentTypeId,

                    // 💡 تم تعديل اسم الحقل هنا ليطابق النموذج الخاص بك 💡
                    OriginalFileName = file.FileName,

                    FilePath = "~/Content/Uploads/Attachments/" + fileName,
                    UploadDate = DateTime.Now
                };

                db.Attachments.Add(attachment);
                db.SaveChanges();

                TempData["SweetSuccess"] = "تم إضافة المستند لأرشيف المحامي بنجاح.";
            }
            else
            {
                TempData["SweetError"] = "يرجى التأكد من اختيار الملف.";
            }

            return RedirectToAction("Index", new { lawyerId = lawyerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteDocument(int id, int lawyerId)
        {
            var attachment = db.Attachments.Find(id);
            if (attachment != null)
            {
                string physicalPath = Server.MapPath(attachment.FilePath);
                if (System.IO.File.Exists(physicalPath)) System.IO.File.Delete(physicalPath);

                db.Attachments.Remove(attachment);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم حذف المستند بنجاح.";
            }

            return RedirectToAction("Index", new { lawyerId = lawyerId });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}