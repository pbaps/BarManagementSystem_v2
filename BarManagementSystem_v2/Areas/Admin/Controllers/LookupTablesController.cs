using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class LookupTablesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==========================================
        // 1. إدارة أنواع المؤهلات (Qualification Types)
        // ==========================================
        public ActionResult QualificationTypes()
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            return View(db.QualificationTypes.OrderBy(q => q.Name).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveQualificationType(int id, string name)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "اسم المؤهل مطلوب.";
                return RedirectToAction("QualificationTypes");
            }

            if (id == 0) // إضافة جديد
            {
                db.QualificationTypes.Add(new QualificationType { Name = name });
                TempData["SuccessMessage"] = "تمت إضافة نوع المؤهل بنجاح.";
            }
            else // تعديل
            {
                var entity = db.QualificationTypes.Find(id);
                if (entity != null)
                {
                    entity.Name = name;
                    TempData["SuccessMessage"] = "تم تعديل بيانات المؤهل بنجاح.";
                }
            }
            db.SaveChanges();
            return RedirectToAction("QualificationTypes");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteQualificationType(int id)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var entity = db.QualificationTypes.Find(id);
            if (entity != null)
            {
                // منع الحذف إذا كان المؤهل مستخدماً في ملفات الخريجين
                var isUsed = db.Qualifications.Any(q => q.QualificationTypeId == id);
                if (isUsed)
                {
                    TempData["ErrorMessage"] = "لا يمكن حذف هذا النوع لأنه مستخدم ومربوط ببيانات بعض الخريجين.";
                }
                else
                {
                    db.QualificationTypes.Remove(entity);
                    db.SaveChanges();
                    TempData["SuccessMessage"] = "تم الحذف بنجاح.";
                }
            }
            return RedirectToAction("QualificationTypes");
        }

        // ==========================================
        // 2. إدارة أنواع المرفقات (Attachment Types)
        // ==========================================
        public ActionResult AttachmentTypes()
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            return View(db.AttachmentTypes.OrderBy(a => a.Name).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveAttachmentType(int id, string name, bool isRequired = false)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "اسم المرفق مطلوب.";
                return RedirectToAction("AttachmentTypes");
            }

            if (id == 0)
            {
                db.AttachmentTypes.Add(new AttachmentType { Name = name, IsRequired = isRequired });
                TempData["SuccessMessage"] = "تمت إضافة نوع المرفق بنجاح.";
            }
            else
            {
                var entity = db.AttachmentTypes.Find(id);
                if (entity != null)
                {
                    entity.Name = name;
                    entity.IsRequired = isRequired; // 💡 يتم تحديث القيمة هنا بنجاح
                    TempData["SuccessMessage"] = "تم تعديل نوع المرفق بنجاح.";
                }
            }
            db.SaveChanges();
            return RedirectToAction("AttachmentTypes");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteAttachmentType(int id)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var entity = db.AttachmentTypes.Find(id);
            if (entity != null)
            {
                var isUsed = db.Attachments.Any(a => a.AttachmentTypeId == id);
                if (isUsed)
                {
                    TempData["ErrorMessage"] = "لا يمكن حذف هذا النوع لأنه مستخدم في ملفات المرفقات الخاصة بالخريجين.";
                }
                else
                {
                    db.AttachmentTypes.Remove(entity);
                    db.SaveChanges();
                    TempData["SuccessMessage"] = "تم الحذف بنجاح.";
                }
            }
            return RedirectToAction("AttachmentTypes");
        }

 

        // ==========================================
        // 3. إدارة أنواع الهويات (National ID Types)
        // ==========================================
        public ActionResult NationalIdTypes()
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            return View(db.NationalIdTypes.OrderBy(n => n.Name).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveNationalIdType(int id, string name)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (id == 0) db.NationalIdTypes.Add(new NationalIdType { Name = name });
            else { var entity = db.NationalIdTypes.Find(id); if (entity != null) entity.Name = name; }

            db.SaveChanges();
            TempData["SuccessMessage"] = "تم حفظ بيانات نوع الهوية بنجاح.";
            return RedirectToAction("NationalIdTypes");
        }

        // ==========================================
        // 4. إدارة العملات (Currencies)
        // ==========================================
        public ActionResult Currencies()
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            return View(db.Currencies.OrderByDescending(c => c.IsLocal).ThenBy(c => c.Name).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveCurrency(int id, string name, string symbol, bool isLocal = false)
        {
            if (!PermissionHelper.HasPermission("LookupTables_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (id == 0)
                db.Currencies.Add(new Currency { Name = name, Symbol = symbol, IsLocal = isLocal });
            else
            {
                var entity = db.Currencies.Find(id);
                if (entity != null) { entity.Name = name; entity.Symbol = symbol; entity.IsLocal = isLocal; }
            }

            db.SaveChanges();
            TempData["SuccessMessage"] = "تم حفظ بيانات العملة بنجاح.";
            return RedirectToAction("Currencies");
        }

        // ==========================================
        // 5. إدارة الحسابات البنكية (Bank Accounts)
        // ==========================================
        public ActionResult BankAccounts()
        {
            if (!PermissionHelper.HasPermission("SystemSettings_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.CurrencyId = new SelectList(db.Currencies, "Id", "Name");
            // جلب حسابات الأصول (البنوك) من الدليل المحاسبي لربطها
            ViewBag.RelatedAccountId = new SelectList(db.Accounts.Where(a => a.Code.StartsWith("11")), "Id", "Name");

            var banks = db.BankAccounts.Include("Currency").Include("RelatedAccount").ToList();
            return View(banks);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveBankAccount(BankAccount model)
        {
            if (!PermissionHelper.HasPermission("SystemSettings_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            string actionType = model.Id == 0 ? "Add Bank Account" : "Edit Bank Account";

            if (model.Id == 0) db.BankAccounts.Add(model);
            else
            {
                var entity = db.BankAccounts.Find(model.Id);
                if (entity != null)
                {
                    entity.BankName = model.BankName;
                    entity.AccountName = model.AccountName;
                    entity.AccountNumber = model.AccountNumber;
                    entity.Iban = model.Iban;
                    entity.CurrencyId = model.CurrencyId;
                    entity.RelatedAccountId = model.RelatedAccountId;
                    entity.IsActive = model.IsActive;
                }
            }
            db.SaveChanges();

            // 💡 توثيق التغييرات البنكية
            AuditService.LogAction(actionType, "LookupTables", $"Bank Account: {model.BankName} - {model.AccountNumber}");

            TempData["SuccessMessage"] = "تم حفظ بيانات الحساب البنكي بنجاح.";
            return RedirectToAction("BankAccounts");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}