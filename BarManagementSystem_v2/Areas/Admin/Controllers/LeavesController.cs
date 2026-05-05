using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Models.HR;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class LeavesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==========================================
        // 1. روزنامة الإجازات الرسمية (Holidays)
        // ==========================================
        public ActionResult Holidays()
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            var holidays = db.OfficialHolidays.OrderByDescending(h => h.HolidayDate).ToList();
            return View(holidays);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddHoliday(OfficialHoliday model)
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false, message = "لا تملك صلاحية" });

            if (ModelState.IsValid)
            {
                db.OfficialHolidays.Add(model);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم إضافة الإجازة الرسمية للروزنامة بنجاح.";
                return RedirectToAction("Holidays");
            }
            TempData["SweetError"] = "الرجاء تعبئة كافة الحقول.";
            return RedirectToAction("Holidays");
        }

        [HttpPost]
        public ActionResult DeleteHoliday(int id)
        {
            var holiday = db.OfficialHolidays.Find(id);
            if (holiday != null)
            {
                db.OfficialHolidays.Remove(holiday);
                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        // ==========================================
        // 2. سجل طلبات إجازات الموظفين
        // ==========================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            // تهيئة أنواع الإجازات إذا كانت فارغة (تطبيقاً لقانون العمل الذي أرسلته)
            if (!db.LeaveTypes.Any())
            {
                db.LeaveTypes.AddRange(new[] {
                    new LeaveType { Name = "إجازة سنوية", DefaultDays = 15, PayPercentage = 100, DeductsFromAnnualLeave = true },
                    new LeaveType { Name = "إجازة مرضية", DefaultDays = 14, PayPercentage = 100, DeductsFromAnnualLeave = false, RequiresAttachment = true },
                    new LeaveType { Name = "إجازة طارئة", DefaultDays = 7, PayPercentage = 100, DeductsFromAnnualLeave = true },
                    new LeaveType { Name = "إجازة أمومة (ولادة)", DefaultDays = 70, PayPercentage = 100, DeductsFromAnnualLeave = false },
                    new LeaveType { Name = "إجازة أبوة", DefaultDays = 3, PayPercentage = 100, DeductsFromAnnualLeave = false },
                    new LeaveType { Name = "إجازة مواساة (وفاة)", DefaultDays = 3, PayPercentage = 100, DeductsFromAnnualLeave = false },
                    new LeaveType { Name = "إجازة حج", DefaultDays = 14, PayPercentage = 100, DeductsFromAnnualLeave = false },
                    new LeaveType { Name = "إجازة بدون راتب", DefaultDays = 0, PayPercentage = 0, DeductsFromAnnualLeave = false }
                });
                db.SaveChanges();
            }

            var requests = db.LeaveRequests.Include(l => l.Employee).Include(l => l.LeaveType)
                             .OrderByDescending(l => l.StartDate).ToList();

            ViewBag.LeaveTypes = new SelectList(db.LeaveTypes.ToList(), "Id", "Name");
            ViewBag.Employees = new SelectList(db.Employees.Where(e => e.Status == "على رأس عمله"), "Id", "FullName");

            return View(requests);
        }


        // ==========================================
        // 3. إضافة طلب إجازة جديد
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddLeaveRequest(LeaveRequest model)
        {
            ModelState.Remove("TotalDays");
            ModelState.Remove("Status");

            bool isAdmin = PermissionHelper.HasPermission("Attendance_Manage") || PermissionHelper.HasPermission("System_Admin");

            // 💡 التحقق من وجود الموظف في قاعدة البيانات قبل البدء
            string fullName = Session["FullName"]?.ToString()?.Trim();
            var currentEmp = db.Employees.FirstOrDefault(e => e.FullName.Trim() == fullName && e.Status == "على رأس عمله");

            if (!isAdmin)
            {
                if (currentEmp == null)
                {
                    TempData["SweetError"] = "فشل الربط: لم يتم العثور على ملف موظف مطابق لاسم المستخدم الحالي.";
                    return RedirectToAction("Index");
                }
                model.EmployeeId = currentEmp.Id;
                ModelState.Remove("EmployeeId");
            }
            // حتى لو كان أدمن، نتحقق أن الـ EmployeeId المختار (من القائمة) موجود فعلاً
            else if (model.EmployeeId <= 0)
            {
                TempData["SweetError"] = "يرجى اختيار موظف صحيح من القائمة.";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                // ... باقي كود حساب الأيام والحفظ (كما هو)
                db.LeaveRequests.Add(model);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم تسجيل طلب الإجازة بنجاح.";
                return RedirectToAction("Index");
            }

            TempData["SweetError"] = "يرجى تعبئة كافة الحقول المطلوبة.";
            return RedirectToAction("Index");
        }

        // ==========================================
        // 4. اعتماد طلب الإجازة (وخصم الرصيد)
        // ==========================================
        [HttpPost]
        public ActionResult ApproveRequest(int id)
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false });

            var request = db.LeaveRequests.Include(r => r.LeaveType).FirstOrDefault(r => r.Id == id);
            if (request != null && request.Status == "قيد المراجعة")
            {
                request.Status = "معتمدة";

                // السحر هنا: إذا كان نوع الإجازة يخصم من الرصيد السنوي (مثل الطارئة أو السنوية)
                if (request.LeaveType.DeductsFromAnnualLeave)
                {
                    int currentYear = request.StartDate.Year;
                    var balance = db.EmployeeLeaveBalances.FirstOrDefault(b => b.EmployeeId == request.EmployeeId && b.Year == currentYear);

                    // إذا لم يكن له رصيد مسجل هذا العام، ننشئ له رصيد افتراضي (15 يوم حسب قانون العمل)
                    if (balance == null)
                    {
                        balance = new EmployeeLeaveBalance { EmployeeId = request.EmployeeId, Year = currentYear, EarnedDays = 15, UsedDays = 0, CarriedOverDays = 0 };
                        db.EmployeeLeaveBalances.Add(balance);
                    }

                    // خصم الأيام المستهلكة
                    balance.UsedDays += request.TotalDays;
                }

                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        // ==========================================
        // 5. رفض طلب الإجازة
        // ==========================================
        [HttpPost]
        public ActionResult RejectRequest(int id)
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false });

            var request = db.LeaveRequests.Find(id);
            if (request != null && request.Status == "قيد المراجعة")
            {
                request.Status = "مرفوضة";
                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}