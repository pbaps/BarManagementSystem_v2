using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Models.HR; // إذا كنت تستخدم مجلد HR، وإلا استخدم Models فقط بناءً على تعديلك الأخير
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class EmployeesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==========================================
        // 1. عرض قائمة الموظفين (HR Dashboard)
        // ==========================================
        public ActionResult Index()
        {
            // يمكنك تخصيص الصلاحية لاحقاً لتكون HR_View مثلاً
            if (!PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            var employees = db.Employees.OrderBy(e => e.FullName).ToList();

            ViewBag.TotalEmployees = employees.Count;
            ViewBag.ActiveEmployees = employees.Count(e => e.Status == "على رأس عمله");
            ViewBag.TotalBasicSalaries = employees.Sum(e => e.BasicSalary);

            return View(employees);
        }

        // ==========================================
        // 2. إضافة موظف جديد (الملف الوظيفي)
        // ==========================================
        [HttpGet]
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            // جلب الأقسام والدوائر الفريدة (غير المكررة) الموجودة حالياً في النظام
            var existingDepartments = db.Employees
                                        .Where(e => !string.IsNullOrEmpty(e.Department))
                                        .Select(e => e.Department)
                                        .Distinct()
                                        .ToList();

            ViewBag.Departments = new SelectList(existingDepartments);

            return View(new Employee { JoinDate = DateTime.Now, Status = "على رأس عمله", AccountType = "حساب بنكي", AnnualIncrementPercentage = 0 });
        }

        // ==========================================
        // 2. إضافة موظف جديد (POST)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Employee model, HttpPostedFileBase photoFile)
        {
            if (!PermissionHelper.HasPermission("HR_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                // معالجة الصورة المرفوعة
                if (photoFile != null && photoFile.ContentLength > 0)
                {
                    string folderPath = Server.MapPath("~/Uploads/Employees/");
                    if (!System.IO.Directory.Exists(folderPath)) System.IO.Directory.CreateDirectory(folderPath);

                    string fileName = Guid.NewGuid().ToString() + System.IO.Path.GetExtension(photoFile.FileName);
                    string path = System.IO.Path.Combine(folderPath, fileName);
                    photoFile.SaveAs(path);
                    model.PhotoPath = "~/Uploads/Employees/" + fileName;
                }

                db.Employees.Add(model);
                db.SaveChanges();

                // 💡 تم تصحيح كلمة employee إلى model ونقلها للداخل 💡
                Services.AuditService.LogAction("إضافة موظف", "HR", $"تم إضافة الموظف {model.FullName} براتب أساسي {model.BasicSalary}");

                TempData["SweetSuccess"] = "تم إنشاء الملف الوظيفي بنجاح. يمكنك الآن إضافة العلاوات والمؤهلات له.";
                return RedirectToAction("Index");
            }

            // 💡 في حالة وجود خطأ في الإدخال، يجب إعادة تعبئة القائمة المنسدلة 💡
            var existingDepartments = db.Employees.Where(e => !string.IsNullOrEmpty(e.Department)).Select(e => e.Department).Distinct().ToList();
            ViewBag.Departments = new SelectList(existingDepartments);
            return View(model);
        }

 





        // ==========================================
        // 3. عرض وتعديل ملف الموظف
        // ==========================================
        [HttpGet]
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("HR_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var employee = db.Employees.Find(id);
            if (employee == null) return HttpNotFound();

            // جلب الأقسام لتعبئة القائمة المنسدلة
            var existingDepartments = db.Employees
                                        .Where(e => !string.IsNullOrEmpty(e.Department))
                                        .Select(e => e.Department)
                                        .Distinct()
                                        .ToList();

            // التأكد من إضافة قسم الموظف الحالي للقائمة في حال تم حذفه من باقي الموظفين
            if (!string.IsNullOrEmpty(employee.Department) && !existingDepartments.Contains(employee.Department))
            {
                existingDepartments.Add(employee.Department);
            }

            ViewBag.Departments = new SelectList(existingDepartments);

            return View(employee);
        }

        // ==========================================
        // 3. تعديل ملف الموظف (POST)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Employee model, HttpPostedFileBase photoFile)
        {
            if (!PermissionHelper.HasPermission("HR_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                var existingEmp = db.Employees.Find(model.Id);
                if (existingEmp != null)
                {
                    // تحديث البيانات الأساسية
                    existingEmp.FullName = model.FullName;
                    existingEmp.NationalId = model.NationalId;
                    existingEmp.DateOfBirth = model.DateOfBirth;
                    existingEmp.JoinDate = model.JoinDate;
                    existingEmp.Department = model.Department;
                    existingEmp.Branch = model.Branch;
                    existingEmp.Status = model.Status;
                    existingEmp.BasicSalary = model.BasicSalary;
                    existingEmp.AnnualIncrementPercentage = model.AnnualIncrementPercentage;
                    existingEmp.AccountType = model.AccountType;
                    existingEmp.BankName = model.BankName;
                    existingEmp.BankBranch = model.BankBranch;
                    existingEmp.AccountNumber = model.AccountNumber;
                    existingEmp.IBAN = model.IBAN;

                    // معالجة الصورة المرفوعة إذا قام بتغييرها
                    if (photoFile != null && photoFile.ContentLength > 0)
                    {
                        string folderPath = Server.MapPath("~/Uploads/Employees/");
                        if (!System.IO.Directory.Exists(folderPath)) System.IO.Directory.CreateDirectory(folderPath);

                        string fileName = Guid.NewGuid().ToString() + System.IO.Path.GetExtension(photoFile.FileName);
                        string path = System.IO.Path.Combine(folderPath, fileName);
                        photoFile.SaveAs(path);
                        existingEmp.PhotoPath = "~/Uploads/Employees/" + fileName;
                    }

                    db.Entry(existingEmp).State = EntityState.Modified;
                    db.SaveChanges();
                    TempData["SweetSuccess"] = "تم تحديث بيانات الموظف بنجاح.";
                    return RedirectToAction("Index");
                }
            }

            // 💡 تم تصحيح الخطأ هنا من employee إلى model، مع إعادة تعبئة الأقسام 💡
            var existingDepts = db.Employees.Where(e => !string.IsNullOrEmpty(e.Department)).Select(e => e.Department).Distinct().ToList();
            if (!string.IsNullOrEmpty(model.Department) && !existingDepts.Contains(model.Department)) existingDepts.Add(model.Department);
            ViewBag.Departments = new SelectList(existingDepts);

            return View(model);
        }

        // ==========================================
        // 4. عرض الملف الوظيفي الشامل (Employee Profile)
        // ==========================================
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("HR_View") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            // التحقق من وجود أنواع بدلات في النظام (تأسيس مبدئي إذا كانت فارغة)
            if (!db.AllowanceTypes.Any())
            {
                db.AllowanceTypes.AddRange(new List<AllowanceType> {
                    new AllowanceType { Name = "علاوة زوجة", IsSubjectToAnnualIncrement = false },
                    new AllowanceType { Name = "علاوة أبناء", IsSubjectToAnnualIncrement = false },
                    new AllowanceType { Name = "علاوة إشراف", IsSubjectToAnnualIncrement = true },
                    new AllowanceType { Name = "علاوة رئيس قسم", IsSubjectToAnnualIncrement = true },
                    new AllowanceType { Name = "علاوة طبيعة عمل", IsSubjectToAnnualIncrement = false },
                    new AllowanceType { Name = "علاوة مؤهل عالي", IsSubjectToAnnualIncrement = true },
                    new AllowanceType { Name = "علاوة مهام أخرى", IsSubjectToAnnualIncrement = false }
                });
                db.SaveChanges();
            }

            var employee = db.Employees
                             .Include(e => e.Allowances.Select(a => a.AllowanceType))
                             .Include(e => e.Deductions)
                             .Include(e => e.Qualifications)
                             .Include(e => e.JobTitles)
                             .FirstOrDefault(e => e.Id == id);

            if (employee == null) return HttpNotFound();

            ViewBag.AllowanceTypes = new SelectList(db.AllowanceTypes.ToList(), "Id", "Name");
            return View(employee);
        }

        // ==========================================
        // 5. إدارة العلاوات (إضافة وحذف)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddAllowance(EmployeeAllowance model)
        {
            if (!PermissionHelper.HasPermission("HR_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false, message = "لا تملك صلاحية." });

            if (model.EmployeeId > 0 && model.AllowanceTypeId > 0 && model.Amount > 0)
            {
                db.EmployeeAllowances.Add(model);
                db.SaveChanges();
                return Json(new { success = true, message = "تمت إضافة العلاوة بنجاح." });
            }
            return Json(new { success = false, message = "بيانات غير مكتملة." });
        }

        [HttpPost]
        public ActionResult DeleteAllowance(int id)
        {
            if (!PermissionHelper.HasPermission("HR_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false });

            var allowance = db.EmployeeAllowances.Find(id);
            if (allowance != null)
            {
                db.EmployeeAllowances.Remove(allowance);
                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        // ==========================================
        // 6. إدارة الخصومات الثابتة (إضافة وحذف)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddDeduction(EmployeeDeduction model)
        {
            if (!PermissionHelper.HasPermission("HR_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false, message = "لا تملك صلاحية." });

            if (model.EmployeeId > 0 && !string.IsNullOrEmpty(model.DeductionName) && model.Amount > 0)
            {
                db.EmployeeDeductions.Add(model);
                db.SaveChanges();
                return Json(new { success = true, message = "تمت إضافة الاستقطاع بنجاح." });
            }
            return Json(new { success = false, message = "بيانات غير مكتملة." });
        }

        [HttpPost]
        public ActionResult DeleteDeduction(int id)
        {
            if (!PermissionHelper.HasPermission("HR_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false });

            var deduction = db.EmployeeDeductions.Find(id);
            if (deduction != null)
            {
                db.EmployeeDeductions.Remove(deduction);
                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}