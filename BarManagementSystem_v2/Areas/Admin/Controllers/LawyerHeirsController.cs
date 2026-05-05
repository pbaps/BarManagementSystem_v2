using BarManagementSystem_v2.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class LawyerHeirsController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض ورثة محامي معين
        public ActionResult Index(int lawyerId)
        {
            var lawyer = db.GraduateApplications.Find(lawyerId);
            if (lawyer == null) return HttpNotFound();

            // جلب الورثة 
            var heirs = db.LawyerHeirs
                .Include(h => h.Documents)
                .Where(h => h.GraduateApplicationId == lawyerId)
                .ToList();

            ViewBag.LawyerId = lawyerId;
            ViewBag.LawyerName = lawyer.ArabicName;

            return View(heirs);
        }

        // 2. إضافة وريث جديد
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(LawyerHeir model)
        {
            if (ModelState.IsValid)
            {
                db.LawyerHeirs.Add(model);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم إضافة الوريث / المستفيد بنجاح.";
            }
            return RedirectToAction("Index", new { lawyerId = model.GraduateApplicationId });
        }

        // 3. إيقاف / تفعيل الصرف لوريث
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleStatus(int heirId)
        {
            var heir = db.LawyerHeirs.Find(heirId);
            if (heir != null)
            {
                heir.PaymentStatus = heir.PaymentStatus == "فعال" ? "موقوف لعدم تحديث البيانات" : "فعال";
                heir.IsActive = heir.PaymentStatus == "فعال";
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم تغيير حالة الصرف للمستفيد.";
            }
            return RedirectToAction("Index", new { lawyerId = heir?.GraduateApplicationId });
        }

        // ============================================================
        // 💡 الإضافة الجديدة: إدارة وثائق الوريث
        // ============================================================

        // 4. عرض شاشة وثائق الوريث
        public ActionResult Documents(int heirId)
        {
            var heir = db.LawyerHeirs.Include(h => h.Lawyer).FirstOrDefault(h => h.Id == heirId);
            if (heir == null) return HttpNotFound();

            var docs = db.HeirDocuments.Where(d => d.LawyerHeirId == heirId).OrderByDescending(d => d.Id).ToList();

            ViewBag.HeirName = heir.HeirName;
            ViewBag.LawyerName = heir.Lawyer.ArabicName;
            ViewBag.LawyerId = heir.GraduateApplicationId;
            ViewBag.HeirId = heirId;

            return View(docs);
        }

        // 5. رفع وثيقة جديدة للوريث
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadDocument(HeirDocument model, HttpPostedFileBase DocumentFile)
        {
            if (ModelState.IsValid)
            {
                // معالجة رفع الملف
                if (DocumentFile != null && DocumentFile.ContentLength > 0)
                {
                    string fileName = System.IO.Path.GetFileName(DocumentFile.FileName);
                    string extension = System.IO.Path.GetExtension(fileName);
                    string newFileName = $"HeirDoc_{model.LawyerHeirId}_{DateTime.Now.Ticks}{extension}";
                    string path = System.IO.Path.Combine(Server.MapPath("~/Uploads/HeirDocuments/"), newFileName);

                    // التأكد من وجود المجلد
                    if (!System.IO.Directory.Exists(Server.MapPath("~/Uploads/HeirDocuments/")))
                        System.IO.Directory.CreateDirectory(Server.MapPath("~/Uploads/HeirDocuments/"));

                    DocumentFile.SaveAs(path);
                    model.DocumentUrl = $"/Uploads/HeirDocuments/{newFileName}";
                }

                // حساب حالة الوثيقة بناءً على تاريخ الانتهاء
                if (model.ExpiryDate.HasValue && model.ExpiryDate.Value < DateTime.Now.Date)
                {
                    model.Status = "منتهية الصلاحية";
                }
                else
                {
                    model.Status = "فعالة";
                }

                db.HeirDocuments.Add(model);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم رفع الوثيقة بنجاح.";
            }
            return RedirectToAction("Documents", new { heirId = model.LawyerHeirId });
        }

        // 6. حذف وثيقة
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteDocument(int id)
        {
            var doc = db.HeirDocuments.Find(id);
            if (doc != null)
            {
                int heirId = doc.LawyerHeirId;
                db.HeirDocuments.Remove(doc);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم حذف الوثيقة بنجاح.";
                return RedirectToAction("Documents", new { heirId = heirId });
            }
            return HttpNotFound();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}