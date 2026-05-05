using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Areas.Members.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class StampShareManagementController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // GET: Admin/StampShareManagement/Manage/5
        public ActionResult Manage(int? id) // id = GraduateApplicationId
        {
            if (!PermissionHelper.HasPermission("Stamps_Financials") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var lawyer = db.GraduateApplications
                           .Include(g => g.ApplicationStatus)
                           .FirstOrDefault(g => g.Id == id);

            if (lawyer == null) return HttpNotFound("لم يتم العثور على ملف المحامي.");

            // 1. جلب الحصص المحجوزة
            var heldShares = db.StampSales
                .Where(s => s.GraduateApplicationId == id && s.IsOnHold == true && s.IsPaidToLawyer == false)
                .OrderByDescending(s => s.SaleDate)
                .ToList();

            // 2. جلب الحصص الجاهزة للدفع
            var releasedShares = db.StampSales
                .Where(s => s.GraduateApplicationId == id && s.IsOnHold == false && s.IsPaidToLawyer == false)
                .OrderByDescending(s => s.SaleDate)
                .ToList();

            var viewModel = new StampShareManagementViewModel
            {
                LawyerId = lawyer.Id,
                LawyerName = lawyer.ArabicName,
                LawyerStatus = lawyer.ApplicationStatus?.Name ?? "غير محدد",
                HeldShares = heldShares,
                ReleasedShares = releasedShares
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ReleaseShares(List<int> selectedSaleIds, int lawyerId)
        {
            if (!PermissionHelper.HasPermission("Stamps_Financials") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (selectedSaleIds == null || !selectedSaleIds.Any())
            {
                TempData["SweetError"] = "الرجاء تحديد معاملة واحدة على الأقل لفك حجزها.";
                return RedirectToAction("Manage", new { id = lawyerId });
            }

            var sharesToRelease = db.StampSales
                .Where(s => s.GraduateApplicationId == lawyerId && selectedSaleIds.Contains(s.Id) && s.IsOnHold == true)
                .ToList();

            foreach (var share in sharesToRelease)
            {
                share.IsOnHold = false;
                share.HoldReason = $"[تم فك الحجز يدوياً بواسطة: {Session["FullName"]}] " + share.HoldReason;
                db.Entry(share).State = EntityState.Modified;
            }

            db.SaveChanges();
            AuditService.LogAction("فك حجز طوابع", "StampShareManagement", $"فك حجز {sharesToRelease.Count} معاملة للمحامي رقم {lawyerId}");

            TempData["SweetSuccess"] = $"تم فك حجز ({sharesToRelease.Count}) معاملة بنجاح وعادت لكشف التسوية.";
            return RedirectToAction("Manage", new { id = lawyerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoldShares(List<int> selectedSaleIds, int lawyerId, string HoldReason)
        {
            if (!PermissionHelper.HasPermission("Stamps_Financials") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (selectedSaleIds == null || !selectedSaleIds.Any())
            {
                TempData["SweetError"] = "الرجاء تحديد معاملة واحدة على الأقل لتطبيق الحجز عليها.";
                return RedirectToAction("Manage", new { id = lawyerId });
            }
            if (string.IsNullOrWhiteSpace(HoldReason))
            {
                TempData["SweetError"] = "الرجاء كتابة سبب الحجز.";
                return RedirectToAction("Manage", new { id = lawyerId });
            }

            var sharesToHold = db.StampSales
                .Where(s => s.GraduateApplicationId == lawyerId && selectedSaleIds.Contains(s.Id) && s.IsOnHold == false && s.IsPaidToLawyer == false)
                .ToList();

            foreach (var share in sharesToHold)
            {
                share.IsOnHold = true;
                share.HoldReason = HoldReason;
                db.Entry(share).State = EntityState.Modified;
            }

            db.SaveChanges();
            AuditService.LogAction("حجز طوابع", "StampShareManagement", $"حجز {sharesToHold.Count} معاملة للمحامي رقم {lawyerId}. السبب: {HoldReason}");

            TempData["SweetSuccess"] = $"تم تجميد وحجز ({sharesToHold.Count}) معاملة بنجاح، ولن تظهر في كشف البنك.";
            return RedirectToAction("Manage", new { id = lawyerId });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}