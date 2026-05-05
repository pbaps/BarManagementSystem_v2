using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Models.HR;
using BarManagementSystem_v2.Services;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class PayrollsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض قائمة مسيرات الرواتب السابقة
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");

            var payrolls = db.Payrolls.OrderByDescending(p => p.Year).ThenByDescending(p => p.Month).ToList();
            return View(payrolls);
        }

        // 2. محرك التوليد الآلي (Generate)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Generate(int year, int month)
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false, message = "غير مصرح لك." });

            // التأكد من عدم وجود مسير رواتب معتمد مسبقاً لنفس الشهر
            if (db.Payrolls.Any(p => p.Year == year && p.Month == month))
            {
                return Json(new { success = false, message = "تم إصدار مسيّر رواتب لهذا الشهر مسبقاً!" });
            }

            // جلب الموظفين الفعالين فقط
            var activeEmployees = db.Employees
                                    .Include(e => e.Allowances)
                                    .Include(e => e.Deductions)
                                    .Where(e => e.Status == "على رأس عمله")
                                    .ToList();

            if (!activeEmployees.Any()) return Json(new { success = false, message = "لا يوجد موظفين فعالين لإصدار رواتب لهم." });

            var payroll = new Payroll
            {
                Year = year,
                Month = month,
                GeneratedDate = DateTime.Now,
                IsApproved = false
            };
            foreach (var emp in activeEmployees)
            {
                decimal totalAllowances = emp.Allowances.Sum(a => a.Amount);
                decimal annualIncrementValue = 0;
                if (emp.AnnualIncrementPercentage > 0)
                {
                    var subjectAllowancesSum = emp.Allowances.Where(a => a.AllowanceType.IsSubjectToAnnualIncrement).Sum(a => a.Amount);
                    annualIncrementValue = (emp.BasicSalary + subjectAllowancesSum) * (emp.AnnualIncrementPercentage / 100m);
                    totalAllowances += annualIncrementValue;
                }

                decimal totalDeductions = emp.Deductions.Sum(d => d.Amount);

                // 💡 حساب قسط السلفة (السابق)
                decimal advanceDeduction = 0;
                var activeAdvances = db.EmployeeAdvances.Where(a => a.EmployeeId == emp.Id && a.RemainingBalance > 0).ToList();
                foreach (var adv in activeAdvances)
                {
                    decimal deductionForThisAdvance = adv.RemainingBalance >= adv.MonthlyInstallment ? adv.MonthlyInstallment : adv.RemainingBalance;
                    advanceDeduction += deductionForThisAdvance;
                }

                // 💡 التحديث الجديد: حساب خصم الغياب آلياً بناءً على سجلات الـ Attendance 💡
                // جلب عدد أيام الغياب المسجلة لهذا الموظف في هذا الشهر والسنة
                // 💡 التحديث الذكي: ربط الغياب بالإجازات الرسمية 💡
                // 1. جلب تواريخ الإجازات الرسمية المدفوعة في هذا الشهر
                var officialHolidays = db.OfficialHolidays
                                         .Where(h => h.HolidayDate.Year == year && h.HolidayDate.Month == month && h.IsPaid)
                                         .Select(h => DbFunctions.TruncateTime(h.HolidayDate))
                                         .ToList();

                // 2. جلب أيام الغياب المسجلة
                var absentRecords = db.AttendanceRecords
                                      .Where(a => a.EmployeeId == emp.Id && a.Date.Year == year && a.Date.Month == month && a.Status == "غياب")
                                      .ToList();

                // 3. فلترة الغياب (لا تحسب الغياب إذا كان يوافق يوم إجازة رسمية!)
                int actualAbsentDays = absentRecords.Count(a => !officialHolidays.Contains(a.Date.Date));

                // حساب قيمة اليوم (الراتب الأساسي / 30) * عدد أيام الغياب الفعلي
                decimal absenceDeductionValue = (emp.BasicSalary / 30m) * actualAbsentDays;

                var detail = new PayrollDetail
                {
                    EmployeeId = emp.Id,
                    BasicSalary = emp.BasicSalary,
                    TotalAllowances = totalAllowances,
                    FixedDeductions = totalDeductions,
                    AdvanceInstallmentDeduction = advanceDeduction,
                    AbsenceDeduction = absenceDeductionValue, // 💡 وضعنا خصم الغياب هنا 💡
                    Notes = ""
                };

                if (annualIncrementValue > 0) detail.Notes += $"علاوة سنوية: {annualIncrementValue:N2}. ";
                if (actualAbsentDays > 0) detail.Notes += $"خصم غياب ({actualAbsentDays} أيام). ";

                payroll.Details.Add(detail);
                payroll.TotalGrossPay += detail.GrossPay;
                payroll.TotalDeductions += detail.TotalDeductions;
            }

            payroll.TotalNetPay = payroll.TotalGrossPay - payroll.TotalDeductions;

            db.Payrolls.Add(payroll);
            db.SaveChanges();

            AuditService.LogAction("توليد مسيّر الرواتب", "Payroll", $"تم توليد كشف رواتب مبدئي لشهر {month}/{year}");
            return Json(new { success = true, message = "تم إعداد مسيّر الرواتب بنجاح وهو الآن بانتظار المراجعة والاعتماد المالي." });
        }

        // 3. عرض تفاصيل كشف الرواتب (للمراجعة والطباعة)
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var payroll = db.Payrolls.Include(p => p.Details.Select(d => d.Employee)).FirstOrDefault(p => p.Id == id);
            if (payroll == null) return HttpNotFound();

            ViewBag.BankAccounts = new SelectList(db.Accounts.Where(a => a.Code.StartsWith("1102") && a.IsTransactional), "Id", "Name");
            return View(payroll);
        }

        // 4. الاعتماد المالي وتوليد القيد (Approve & Post)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(int payrollId, int bankAccountId)
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return Json(new { success = false, message = "غير مصرح لك." });

            using (var accService = new AccountingService(db))
            {
                bool posted = accService.GenerateEntryForPayroll(payrollId, bankAccountId, (int)Session["UserId"]);
                if (posted)
                {
                    // 💡 التحديث الجديد: تخفيض أرصدة السلف للموظفين بعد اعتماد القيد بنجاح 💡
                    var payroll = db.Payrolls.Include(p => p.Details).FirstOrDefault(p => p.Id == payrollId);
                    foreach (var detail in payroll.Details.Where(d => d.AdvanceInstallmentDeduction > 0))
                    {
                        var activeAdvances = db.EmployeeAdvances.Where(a => a.EmployeeId == detail.EmployeeId && a.RemainingBalance > 0).OrderBy(a => a.RequestDate).ToList();
                        decimal amountToDeduct = detail.AdvanceInstallmentDeduction;

                        foreach (var adv in activeAdvances)
                        {
                            if (amountToDeduct <= 0) break;
                            decimal deduction = Math.Min(amountToDeduct, adv.RemainingBalance);
                            adv.RemainingBalance -= deduction; // تخفيض الرصيد
                            amountToDeduct -= deduction;
                            db.Entry(adv).State = EntityState.Modified;
                        }
                    }
                    db.SaveChanges(); // حفظ التعديلات في السلف

                    AuditService.LogAction("اعتماد رواتب", "Payroll", $"تم اعتماد رواتب وصرفها من البنك وتخفيض أرصدة السلف.");
                    return Json(new { success = true, message = "تم اعتماد الرواتب، وتوليد القيد المركب، وتخفيض أرصدة سلف الموظفين بنجاح!" });
                }
            }
            return Json(new { success = false, message = "حدث خطأ أثناء توليد القيد المحاسبي. تأكد من إعدادات الدليل المحاسبي." });
        }

        [HttpPost]
        public ActionResult Delete(int id)
        {
            // 💡 التحديث: قمنا بجلب المسيّر مع تفاصيله (الأبناء) لحذفهم معاً 💡
            var payroll = db.Payrolls.Include(p => p.Details).FirstOrDefault(p => p.Id == id);

            if (payroll != null && !payroll.IsApproved)
            {
                // 1. حذف التفاصيل أولاً (الأبناء) لتجنب خطأ قاعدة البيانات
                db.PayrollDetails.RemoveRange(payroll.Details);

                // 2. حذف المسيّر الرئيسي (الأب)
                db.Payrolls.Remove(payroll);

                db.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        // 5. شاشة الطباعة المستقلة للمدير (A4 Landscape)
        public ActionResult Print(int? id)
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var payroll = db.Payrolls.Include(p => p.Details.Select(d => d.Employee)).FirstOrDefault(p => p.Id == id);
            if (payroll == null) return HttpNotFound();

            return View(payroll); // ستذهب إلى صفحة Print.cshtml المستقلة
        }

        // ==========================================
        // 6. طباعة قسيمة راتب الموظف (Payslip)
        // ==========================================
        public ActionResult Payslip(int? id)
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            // لاحظ أننا نبحث هنا برقم الـ PayrollDetail وليس الـ Payroll
            var detail = db.PayrollDetails
                           .Include(d => d.Employee)
                           .Include(d => d.Payroll)
                           .FirstOrDefault(d => d.Id == id);

            if (detail == null) return HttpNotFound();

            return View(detail); // ستذهب لصفحة Payslip.cshtml
        }

        // ==========================================
        // 7. طباعة كتاب البنك (Bank Transfer Letter)
        // ==========================================
        public ActionResult BankLetter(int? id)
        {
            if (!PermissionHelper.HasPermission("Payroll_Manage") && !PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var payroll = db.Payrolls.Include(p => p.Details.Select(d => d.Employee)).FirstOrDefault(p => p.Id == id);
            if (payroll == null) return HttpNotFound();

            return View(payroll); // ستذهب لصفحة BankLetter.cshtml
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}