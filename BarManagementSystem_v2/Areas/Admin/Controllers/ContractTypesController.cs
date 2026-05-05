using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ContractTypesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var contractTypes = db.ContractTypes.Include(c => c.Currency).ToList();
            return View(contractTypes);
        }

        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            ViewBag.CurrencyId = new SelectList(db.Currencies, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Id,Name,CurrencyId,BaseFee,HasRelativeFee,RelativeFeePercentage,IsPercentageSplit,LawyerAmount,BarAmount,LawyerPercentage,BarPercentage")] ContractType contractType)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            ModelState.Remove("RelativeFeePercentage");
            ModelState.Remove("LawyerAmount");
            ModelState.Remove("BarAmount");
            ModelState.Remove("LawyerPercentage");
            ModelState.Remove("BarPercentage");

            if (contractType.HasRelativeFee)
            {
                if (!contractType.RelativeFeePercentage.HasValue || contractType.RelativeFeePercentage <= 0)
                    ModelState.AddModelError("RelativeFeePercentage", "يجب تحديد نسبة الرسم الإضافي (مثال 0.05).");
            }
            else { contractType.RelativeFeePercentage = null; }

            if (contractType.IsPercentageSplit)
            {
                contractType.LawyerAmount = null;
                contractType.BarAmount = null;
                if (!contractType.LawyerPercentage.HasValue || !contractType.BarPercentage.HasValue || (contractType.LawyerPercentage + contractType.BarPercentage != 1.00m))
                    ModelState.AddModelError("LawyerPercentage", "مجموع الحصص يجب أن يساوي 1 صحيح (مثال: 0.60 و 0.40).");
            }
            else
            {
                contractType.LawyerPercentage = null;
                contractType.BarPercentage = null;
                if (!contractType.LawyerAmount.HasValue || !contractType.BarAmount.HasValue)
                    ModelState.AddModelError("LawyerAmount", "يرجى تحديد حصة المحامي والنقابة.");

                if (!contractType.HasRelativeFee && contractType.LawyerAmount + contractType.BarAmount != contractType.BaseFee)
                    ModelState.AddModelError("LawyerAmount", "مجموع المبالغ المقطوعة يجب أن يساوي الرسم الأساسي.");
            }

            if (ModelState.IsValid)
            {
                db.ContractTypes.Add(contractType);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم حفظ نوع العقد بقواعده الديناميكية بنجاح.";
                return RedirectToAction("Index");
            }

            ViewBag.CurrencyId = new SelectList(db.Currencies, "Id", "Name", contractType.CurrencyId);
            return View(contractType);
        }

        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            ContractType contractType = db.ContractTypes.Find(id);
            if (contractType == null) return HttpNotFound();

            ViewBag.CurrencyId = new SelectList(db.Currencies, "Id", "Name", contractType.CurrencyId);
            return View(contractType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Name,CurrencyId,BaseFee,HasRelativeFee,RelativeFeePercentage,IsPercentageSplit,LawyerAmount,BarAmount,LawyerPercentage,BarPercentage")] ContractType contractType)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            ModelState.Remove("RelativeFeePercentage");
            ModelState.Remove("LawyerAmount");
            ModelState.Remove("BarAmount");
            ModelState.Remove("LawyerPercentage");
            ModelState.Remove("BarPercentage");

            if (contractType.HasRelativeFee)
            {
                if (!contractType.RelativeFeePercentage.HasValue || contractType.RelativeFeePercentage <= 0)
                    ModelState.AddModelError("RelativeFeePercentage", "يجب تحديد نسبة الرسم الإضافي (مثال 0.05).");
            }
            else { contractType.RelativeFeePercentage = null; }

            if (contractType.IsPercentageSplit)
            {
                contractType.LawyerAmount = null;
                contractType.BarAmount = null;
                if (!contractType.LawyerPercentage.HasValue || !contractType.BarPercentage.HasValue || (contractType.LawyerPercentage + contractType.BarPercentage != 1.00m))
                    ModelState.AddModelError("LawyerPercentage", "مجموع الحصص يجب أن يساوي 1 صحيح (مثال: 0.60 و 0.40).");
            }
            else
            {
                contractType.LawyerPercentage = null;
                contractType.BarPercentage = null;
                if (!contractType.LawyerAmount.HasValue || !contractType.BarAmount.HasValue)
                    ModelState.AddModelError("LawyerAmount", "يرجى تحديد حصة المحامي والنقابة.");

                if (!contractType.HasRelativeFee && contractType.LawyerAmount + contractType.BarAmount != contractType.BaseFee)
                    ModelState.AddModelError("LawyerAmount", "مجموع المبالغ المقطوعة يجب أن يساوي الرسم الأساسي.");
            }

            if (ModelState.IsValid)
            {
                db.Entry(contractType).State = EntityState.Modified;
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم تعديل نوع العقد بنجاح.";
                return RedirectToAction("Index");
            }

            ViewBag.CurrencyId = new SelectList(db.Currencies, "Id", "Name", contractType.CurrencyId);
            return View(contractType);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}