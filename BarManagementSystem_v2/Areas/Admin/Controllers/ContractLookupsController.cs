using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ContractLookupsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // دالة التحقق من الصلاحيات المشتركة
        private bool HasManagePermission()
        {
            return PermissionHelper.HasPermission("LookupTables_Manage") || PermissionHelper.HasPermission("System_Admin");
        }

        // ============================================================
        // 1. عرض جميع الجداول (Index)
        // ============================================================
        [HttpGet]
        public ActionResult Index()
        {
            if (!HasManagePermission())
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            ViewBag.ExemptionReasons = db.ContractExemptionReasons.ToList();
            ViewBag.PartyRoles = db.PartyRoles.ToList();
            ViewBag.Provinces = db.Provinces.ToList();
            ViewBag.MinorRelationships = db.MinorRelationships.ToList(); // تمت إضافته لصلة القاصر

            return View();
        }

        // ============================================================
        // 2. إدارة أسباب الإعفاء (Exemption Reasons)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveExemptionReason(ContractExemptionReason model)
        {
            if (!HasManagePermission()) return new HttpStatusCodeResult(HttpStatusCode.Forbidden);

            if (ModelState.IsValid)
            {
                if (model.Id > 0)
                {
                    db.Entry(model).State = EntityState.Modified;
                    TempData["SweetSuccess"] = "تم التعديل بنجاح.";
                }
                else
                {
                    db.ContractExemptionReasons.Add(model);
                    TempData["SweetSuccess"] = "تمت الإضافة بنجاح.";
                }
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteExemptionReason(int id)
        {
            if (!HasManagePermission()) return new HttpStatusCodeResult(HttpStatusCode.Forbidden);

            var item = db.ContractExemptionReasons.Find(id);
            if (item != null)
            {
                db.ContractExemptionReasons.Remove(item);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم الحذف بنجاح.";
            }
            return RedirectToAction("Index");
        }

        // ============================================================
        // 3. إدارة صفات أطراف العقد (Party Roles)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SavePartyRole(PartyRole model)
        {
            if (!HasManagePermission()) return new HttpStatusCodeResult(HttpStatusCode.Forbidden);

            if (ModelState.IsValid)
            {
                if (model.Id > 0)
                {
                    db.Entry(model).State = EntityState.Modified;
                    TempData["SweetSuccess"] = "تم التعديل بنجاح.";
                }
                else
                {
                    db.PartyRoles.Add(model);
                    TempData["SweetSuccess"] = "تمت الإضافة بنجاح.";
                }
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeletePartyRole(int id)
        {
            if (!HasManagePermission()) return new HttpStatusCodeResult(HttpStatusCode.Forbidden);

            var item = db.PartyRoles.Find(id);
            if (item != null)
            {
                db.PartyRoles.Remove(item);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم الحذف بنجاح.";
            }
            return RedirectToAction("Index");
        }

        // ============================================================
        // 4. إدارة المحافظات (Provinces)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveProvince(Province model)
        {
            if (!HasManagePermission()) return new HttpStatusCodeResult(HttpStatusCode.Forbidden);

            if (ModelState.IsValid)
            {
                if (model.Id > 0)
                {
                    db.Entry(model).State = EntityState.Modified;
                    TempData["SweetSuccess"] = "تم التعديل بنجاح.";
                }
                else
                {
                    db.Provinces.Add(model);
                    TempData["SweetSuccess"] = "تمت الإضافة بنجاح.";
                }
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteProvince(int id)
        {
            if (!HasManagePermission()) return new HttpStatusCodeResult(HttpStatusCode.Forbidden);

            var item = db.Provinces.Find(id);
            if (item != null)
            {
                db.Provinces.Remove(item);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم الحذف بنجاح.";
            }
            return RedirectToAction("Index");
        }

        // ============================================================
        // 5. صلات القرابة للقصر (Minor Relationships)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveMinorRelationship(MinorRelationship model)
        {
            if (!HasManagePermission()) return new HttpStatusCodeResult(HttpStatusCode.Forbidden);

            if (ModelState.IsValid)
            {
                if (model.Id > 0)
                {
                    db.Entry(model).State = EntityState.Modified;
                    TempData["SweetSuccess"] = "تم التعديل بنجاح.";
                }
                else
                {
                    db.MinorRelationships.Add(model);
                    TempData["SweetSuccess"] = "تمت الإضافة بنجاح.";
                }
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteMinorRelationship(int id)
        {
            if (!HasManagePermission()) return new HttpStatusCodeResult(HttpStatusCode.Forbidden);

            var item = db.MinorRelationships.Find(id);
            if (item != null)
            {
                db.MinorRelationships.Remove(item);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم الحذف بنجاح.";
            }
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}