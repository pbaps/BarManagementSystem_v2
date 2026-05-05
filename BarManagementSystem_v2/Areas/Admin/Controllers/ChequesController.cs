using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ChequesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض محفظة الشيكات
        public ActionResult Index(string status = "برسم التحصيل")
        {
            if (!PermissionHelper.HasPermission("Financials_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.CurrentStatus = status;
            var cheques = db.Cheques.Include(c => c.BankAccount)
                                    .Where(c => c.Status == status)
                                    .OrderBy(c => c.DueDate)
                                    .ToList();

            ViewBag.PendingCount = db.Cheques.Count(c => c.Status == "برسم التحصيل");
            ViewBag.ClearedCount = db.Cheques.Count(c => c.Status == "محصل");
            ViewBag.BouncedCount = db.Cheques.Count(c => c.Status == "مرتجع");

            return View(cheques);
        }

        // 2. إدخال شيك جديد لمحفظة النقابة
        [HttpGet]
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Financials_Add")) return RedirectToAction("AccessDenied", "AdminLogin");
            ViewBag.BankAccountId = new SelectList(db.BankAccounts.Where(b => b.IsActive), "Id", "BankName");
            return View(new Cheque { DueDate = DateTime.Now.AddDays(30), Type = "وارد", Status = "برسم التحصيل" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Cheque cheque)
        {
            if (!PermissionHelper.HasPermission("Financials_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                db.Cheques.Add(cheque);
                db.SaveChanges();

                AuditService.LogAction("إضافة شيك", "Cheques", $"تم إدخال شيك {cheque.Type} برقم {cheque.ChequeNumber} بقيمة {cheque.Amount}");
                TempData["SweetSuccess"] = "تم إضافة الشيك إلى محفظة النقابة بنجاح وهو الآن برسم التحصيل.";
                return RedirectToAction("Index");
            }
            ViewBag.BankAccountId = new SelectList(db.BankAccounts.Where(b => b.IsActive), "Id", "BankName", cheque.BankAccountId);
            return View(cheque);
        }

        // 3. تحصيل الشيك (Clearance) - يتولد عنه قيد
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MarkAsCleared(int id)
        {
            if (!PermissionHelper.HasPermission("Financials_Add")) return Json(new { success = false, message = "لا تملك صلاحية تحصيل الشيكات." });

            var cheque = db.Cheques.Find(id);
            if (cheque == null || cheque.Status != "برسم التحصيل")
                return Json(new { success = false, message = "الشيك غير متاح للتحصيل." });

            cheque.Status = "محصل";
            cheque.StatusDate = DateTime.Now;
            db.Entry(cheque).State = EntityState.Modified;
            db.SaveChanges();

            // توليد القيد المحاسبي للتحصيل
            if (cheque.Type == "وارد")
            {
                using (var accService = new AccountingService(db))
                {
                    bool posted = accService.GenerateEntryForChequeClearance(cheque.Id, (int)Session["UserId"]);
                    if (!posted) return Json(new { success = false, message = "تم التحصيل ولكن فشل توليد القيد المحاسبي. تأكد من وجود حساب (شيكات برسم التحصيل)." });
                }
            }

            AuditService.LogAction("تحصيل شيك", "Cheques", $"تم تحصيل شيك رقم {cheque.ChequeNumber}");
            return Json(new { success = true, message = "تم تحصيل الشيك وإيداع المبلغ في حساب البنك وتوليد القيد بنجاح." });
        }

        // 4. إرجاع الشيك (Bounced)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MarkAsBounced(int id)
        {
            if (!PermissionHelper.HasPermission("Financials_Add")) return Json(new { success = false, message = "غير مصرح." });

            var cheque = db.Cheques.Find(id);
            if (cheque != null)
            {
                cheque.Status = "مرتجع";
                cheque.StatusDate = DateTime.Now;
                db.Entry(cheque).State = EntityState.Modified;
                db.SaveChanges();
                AuditService.LogAction("إرجاع شيك", "Cheques", $"تم إرجاع شيك رقم {cheque.ChequeNumber}");
                return Json(new { success = true, message = "تم تحويل حالة الشيك إلى مرتجع." });
            }
            return Json(new { success = false, message = "لم يتم العثور على الشيك." });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}