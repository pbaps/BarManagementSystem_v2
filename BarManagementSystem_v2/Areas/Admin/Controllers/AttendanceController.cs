using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Models.HR;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class AttendanceController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==========================================
        // 1. عرض سجل الحضور اليومي (الكشف الجماعي السريع)
        // ==========================================
        public ActionResult Index(DateTime? date)
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            DateTime selectedDate = date ?? DateTime.Today;
            ViewBag.CurrentDate = selectedDate;

            var records = db.AttendanceRecords.Include(a => a.Employee)
                            .Where(a => DbFunctions.TruncateTime(a.Date) == selectedDate.Date)
                            .OrderBy(a => a.Employee.FullName).ToList();

            // 💡 التحديث الذكي: توليد السجلات للموظفين "الناقصين" فقط، وليس الكشف بالكامل 💡
            if (selectedDate <= DateTime.Today)
            {
                var activeEmployees = db.Employees.Where(e => e.Status == "على رأس عمله").ToList();
                var existingEmpIds = records.Select(r => r.EmployeeId).ToList();

                // تحديد الموظفين الذين لم يتم إنشاء سجل لهم بعد
                var missingEmployees = activeEmployees.Where(e => !existingEmpIds.Contains(e.Id)).ToList();

                if (missingEmployees.Any())
                {
                    foreach (var emp in missingEmployees)
                    {
                        db.AttendanceRecords.Add(new AttendanceRecord
                        {
                            EmployeeId = emp.Id,
                            Date = selectedDate,
                            Status = "حاضر",
                            CheckInTime = new TimeSpan(8, 0, 0), // افتراضي 8 صباحاً
                            CheckOutTime = null // 💡 تركناه فارغاً لتسمح للبصمة السريعة بتسجيل الانصراف للموظف
                        });
                    }
                    db.SaveChanges();

                    // إعادة جلب البيانات بعد التوليد
                    records = db.AttendanceRecords.Include(a => a.Employee)
                                .Where(a => DbFunctions.TruncateTime(a.Date) == selectedDate.Date)
                                .OrderBy(a => a.Employee.FullName).ToList();
                }
            }

            return View(records);
        }

        // ==========================================
        // 2. حفظ التعديلات الجماعية لليومية (من شاشة Index)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveDailyAttendance(List<AttendanceRecord> records, DateTime targetDate)
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false });

            if (records != null && records.Any())
            {
                foreach (var item in records)
                {
                    var existing = db.AttendanceRecords.Find(item.Id);
                    if (existing != null)
                    {
                        existing.CheckInTime = item.CheckInTime;
                        existing.CheckOutTime = item.CheckOutTime;
                        existing.Status = item.Status;
                        existing.Notes = item.Notes;
                        db.Entry(existing).State = EntityState.Modified;
                    }
                }
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم حفظ وتحديث كشف الحضور بنجاح.";
            }
            return RedirectToAction("Index", new { date = targetDate });
        }

        // ==========================================
        // 3. شاشة تسجيل الحضور الفردي (الكود الأصلي الخاص بك)
        // ==========================================
        [HttpGet]
        public ActionResult Register()
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.EmployeeId = new SelectList(db.Employees.Where(e => e.Status == "على رأس عمله"), "Id", "FullName");
            return View(new AttendanceRecord { Date = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(AttendanceRecord model)
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                var existingRecord = db.AttendanceRecords.FirstOrDefault(a => a.EmployeeId == model.EmployeeId && DbFunctions.TruncateTime(a.Date) == model.Date.Date);

                if (existingRecord != null)
                {
                    // إذا كان مسجل مسبقاً (من التوليد الآلي)، نقوم بتحديث وقت الدخول بدلاً من رفضه
                    if (model.Status == "حضور") existingRecord.CheckInTime = DateTime.Now.TimeOfDay;
                    existingRecord.Status = model.Status;
                    existingRecord.Notes = model.Notes;
                    // existingRecord.RegisteredBy = Session["FullName"]?.ToString();

                    db.Entry(existingRecord).State = EntityState.Modified;
                }
                else
                {
                    // model.RegisteredBy = Session["FullName"]?.ToString();
                    if (model.Status == "حضور") model.CheckInTime = DateTime.Now.TimeOfDay;
                    db.AttendanceRecords.Add(model);
                }

                db.SaveChanges();
                TempData["SweetSuccess"] = "تم تسجيل حركة الحضور/الغياب بنجاح.";
                return RedirectToAction("Index");
            }

            ViewBag.EmployeeId = new SelectList(db.Employees.Where(e => e.Status == "على رأس عمله"), "Id", "FullName", model.EmployeeId);
            return View(model);
        }

        // ==========================================
        // 4. نظام الأذونات والمغادرات (الجديد)
        // ==========================================
        public ActionResult Excuses()
        {
            if (!PermissionHelper.HasPermission("Attendance_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.Employees = new SelectList(db.Employees.Where(e => e.Status == "على رأس عمله"), "Id", "FullName");
            var excuses = db.ExcuseRequests.Include(e => e.Employee).OrderByDescending(e => e.ExcuseDate).ToList();
            return View(excuses);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddExcuse(ExcuseRequest model)
        {
            ModelState.Remove("Status");

            bool isAdmin = PermissionHelper.HasPermission("Attendance_Manage") || PermissionHelper.HasPermission("System_Admin");
            string fullName = Session["FullName"]?.ToString()?.Trim();
            var currentEmp = db.Employees.FirstOrDefault(e => e.FullName.Trim() == fullName && e.Status == "على رأس عمله");

            if (!isAdmin)
            {
                if (currentEmp == null)
                {
                    TempData["SweetError"] = "عفواً، لا يمكن تقديم طلب إذن لأن حسابك غير مرتبط بملف موظف فعال.";
                    return RedirectToAction("Excuses");
                }
                model.EmployeeId = currentEmp.Id;
                ModelState.Remove("EmployeeId");
            }

            if (ModelState.IsValid)
            {
                model.Status = "قيد المراجعة";
                db.ExcuseRequests.Add(model);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم تقديم طلب الإذن بنجاح.";
            }
            else
            {
                TempData["SweetError"] = "يرجى التأكد من إدخال كافة البيانات (التاريخ والوقت والسبب).";
            }

            return RedirectToAction("Excuses");
        }

        [HttpPost]
        public ActionResult UpdateExcuseStatus(int id, string status)
        {
            var excuse = db.ExcuseRequests.Find(id);
            if (excuse != null)
            {
                excuse.Status = status;
                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        // ==========================================
        // 5. حذف حركة يومية
        // ==========================================
        [HttpPost]
        public ActionResult Delete(int id)
        {
            var record = db.AttendanceRecords.Find(id);
            if (record != null)
            {
                db.AttendanceRecords.Remove(record);
                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

 
        // ==========================================
        // 6. تسجيل الحضور والانصراف السريع (من الشريط العلوي)
        // ==========================================
        [HttpPost]
        public ActionResult QuickPunch()
        {
            // 💡 1. جلب الاسم وإزالة أي مسافات زائدة من البداية والنهاية
            string fullName = Session["FullName"]?.ToString()?.Trim();

            if (string.IsNullOrEmpty(fullName))
                return Json(new { success = false, message = "انتهت الجلسة، يرجى تسجيل الدخول مجدداً." });

            // 💡 2. البحث بمرونة (Trim) للتغلب على مشكلة المسافات في قاعدة البيانات
            var emp = db.Employees.FirstOrDefault(e => e.FullName.Trim() == fullName && e.Status == "على رأس عمله");

            if (emp == null)
            {
                // 💡 3. طباعة الاسم المبحوث عنه بدقة ليقوم الإدمن بنسخه
                return Json(new { success = false, message = $"حسابك ({fullName}) غير مرتبط بملف موظف بنفس الاسم تماماً، أو أن الحالة ليست 'على رأس عمله'. يرجى التأكد من تطابق (الهمزات والتاء المربوطة)." });
            }

            var today = DateTime.Today;
            var record = db.AttendanceRecords.FirstOrDefault(a => a.EmployeeId == emp.Id && DbFunctions.TruncateTime(a.Date) == today);

            // 1. إذا لم يكن له سجل اليوم -> تسجيل حضور
            if (record == null)
            {
                record = new AttendanceRecord
                {
                    EmployeeId = emp.Id,
                    Date = today,
                    Status = "حاضر",
                    CheckInTime = DateTime.Now.TimeOfDay
                };
                db.AttendanceRecords.Add(record);
                db.SaveChanges();
                return Json(new { success = true, message = "تم تسجيل الحضور بنجاح.", time = record.CheckInTime.Value.ToString(@"hh\:mm") });
            }
            // 2. إذا حضر ولم ينصرف -> تسجيل انصراف
            else if (record.CheckInTime != null && record.CheckOutTime == null)
            {
                record.CheckOutTime = DateTime.Now.TimeOfDay;
                db.Entry(record).State = EntityState.Modified;
                db.SaveChanges();
                return Json(new { success = true, message = "تم تسجيل الانصراف بنجاح.", time = record.CheckOutTime.Value.ToString(@"hh\:mm") });
            }
            // 3. إذا سجل حضور وانصراف مسبقاً
            else
            {
                return Json(new { success = false, message = "لقد قمت بتسجيل الحضور والانصراف لهذا اليوم مسبقاً!" });
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}