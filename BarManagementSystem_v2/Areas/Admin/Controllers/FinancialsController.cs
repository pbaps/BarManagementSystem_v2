using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class FinancialsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            // تأكد من صلاحيات قسم الحسابات
            if (!PermissionHelper.HasPermission("Financials_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var today = DateTime.Today;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);

            var viewModel = new FinancialDashboardViewModel();

            // حساب الإيرادات (بافتراض أن القسيمة PaymentVoucher تحتوي على حقل TotalAmount)
            // إذا كان اسم الحقل مختلفاً لديك، قم بتعديل TotalAmount إلى اسم الحقل الصحيح.
            try
            {
                viewModel.TodayRevenue = db.Receipts
                    .Where(r => DbFunctions.TruncateTime(r.CreationDate) == today)
                    .Select(r => r.PaymentVoucher.TotalAmount)
                    .DefaultIfEmpty(0)
                    .Sum();

                viewModel.CurrentMonthRevenue = db.Receipts
                    .Where(r => r.CreationDate >= startOfMonth)
                    .Select(r => r.PaymentVoucher.TotalAmount)
                    .DefaultIfEmpty(0)
                    .Sum();
            }
            catch
            {
                // في حال وجود خطأ في أسماء الحقول يتم التصفير مؤقتاً
                viewModel.TodayRevenue = 0;
                viewModel.CurrentMonthRevenue = 0;
            }

            viewModel.TotalReceiptsThisMonth = db.Receipts.Count(r => r.CreationDate >= startOfMonth);

            // القسائم المعلقة التي لم تسدد (أو لم يُصدر لها إيصال)
 
            // في دالة Index داخل FinancialsController.cs
            viewModel.PendingVouchersCount = db.PaymentVouchers.Count(v => v.Status == "صادر" || v.Status == "مرفوض" ||  v.Status == "قيد الانتظار" || v.Status == "غير مسدد");
            // جلب آخر 5 إيصالات 
            viewModel.RecentReceipts = db.Receipts
                .Include(r => r.PaymentVoucher)
                .Include(r => r.PaymentVoucher.GraduateApplication)
                .OrderByDescending(r => r.CreationDate)
                .Take(5)
                .ToList();

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RunAnnualBilling(int year,
           decimal advPractice, decimal advCard, decimal advCooperation, decimal baseAdvPension, decimal advFellowship, decimal advOther,
           decimal traRenewal, decimal traCooperation)
        {
            if (!PermissionHelper.HasPermission("System_Admin"))
                return Json(new { success = false, message = "صلاحيات غير كافية" });

            // ====================================================================
            // 💡 الحل الجذري: التأكد من وجود سجلات أساسية وجلب الـ IDs الحقيقية 💡
            // ====================================================================
            var defaultBank = db.BankAccounts.FirstOrDefault();
            var defaultFeeType = db.FeeTypes.FirstOrDefault();

            if (defaultBank == null || defaultFeeType == null)
            {
                return Json(new { success = false, message = "فشل التوليد: يجب إضافة (حساب بنكي) واحد و (نوع رسوم) واحد على الأقل في إعدادات النظام لتتمكن من توليد القسائم." });
            }

            int bankId = defaultBank.Id;
            int feeId = defaultFeeType.Id;

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    int createdCount = 0;
                    var members = db.GraduateApplications
                        .Where(a => a.ApplicationStatus.Name == "محامي مزاول" || a.ApplicationStatus.Name == "متدرب مقيد")
                        .ToList();

                    int currentUserId = (int?)Session["UserId"] ?? 0;
                    string currentUserName = (string)Session["UserName"] ?? "النظام الآلي";

                    foreach (var member in members)
                    {
                        bool alreadyBilled = db.PaymentVouchers.Any(v =>
                            v.GraduateApplicationId == member.Id &&
                            v.CheckNumber != null &&
                            v.CheckNumber.Contains("تجديد") &&
                            v.CheckNumber.Contains(year.ToString()));

                        if (!alreadyBilled)
                        {
                            var voucher = new PaymentVoucher
                            {
                                GraduateApplicationId = member.Id,
                                CheckNumber = $"تجديد اشتراك سنوي لعام {year}",
                                ExpiryDate = new DateTime(year, 12, 31),
                                IssueDate = DateTime.Now,
                                PaymentMethod = "نقدي/بنكي",
                                Status = "مسودة",
                                IssuedByUserId = currentUserId,
                                IssuedByUserName = currentUserName,
                                IsReceiptUploaded = false,
                                VoucherDetails = new List<VoucherDetail>()
                            };

                            decimal totalAmount = 0;

                            if (member.ApplicationStatus.Name == "محامي مزاول")
                            {
                                int age = DateTime.Now.Year - member.BirthDate.Year;
                                decimal actualPensionFee = baseAdvPension;
                                if (age >= 40 && age <= 50) actualPensionFee += 20;
                                else if (age > 50) actualPensionFee += 40;

                                // 💡 استخدام المعرفات الحقيقية هنا بدلاً من 1 الوهمية
                                voucher.VoucherDetails.Add(new VoucherDetail { Description = "رسوم مزاولة", Amount = advPractice, FeeTypeId = feeId, BankAccountId = bankId });
                                voucher.VoucherDetails.Add(new VoucherDetail { Description = "رسوم بطاقة", Amount = advCard, FeeTypeId = feeId, BankAccountId = bankId });
                                voucher.VoucherDetails.Add(new VoucherDetail { Description = "رسوم صندوق التعاون", Amount = advCooperation, FeeTypeId = feeId, BankAccountId = bankId });
                                voucher.VoucherDetails.Add(new VoucherDetail { Description = $"رسوم التقاعد (فئة عمرية {age})", Amount = actualPensionFee, FeeTypeId = feeId, BankAccountId = bankId });
                                voucher.VoucherDetails.Add(new VoucherDetail { Description = "رسوم زمالة", Amount = advFellowship, FeeTypeId = feeId, BankAccountId = bankId });

                                if (advOther > 0)
                                    voucher.VoucherDetails.Add(new VoucherDetail { Description = "رسوم أخرى", Amount = advOther, FeeTypeId = feeId, BankAccountId = bankId });

                                totalAmount = advPractice + advCard + advCooperation + actualPensionFee + advFellowship + advOther;
                            }
                            else if (member.ApplicationStatus.Name == "متدرب مقيد")
                            {
                                voucher.VoucherDetails.Add(new VoucherDetail { Description = "رسوم تجديد تدريب", Amount = traRenewal, FeeTypeId = feeId, BankAccountId = bankId });
                                voucher.VoucherDetails.Add(new VoucherDetail { Description = "رسوم صندوق تعاون (متدربين)", Amount = traCooperation, FeeTypeId = feeId, BankAccountId = bankId });

                                totalAmount = traRenewal + traCooperation;
                            }

                            voucher.TotalAmount = totalAmount;
                            db.PaymentVouchers.Add(voucher);
                            createdCount++;
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    return Json(new { success = true, message = $"تم توليد {createdCount} قسيمة بنجاح كمسودات، شاملة التفنيد المالي لكل محامي." });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    // 💡 جلب الخطأ الداخلي الحقيقي لتسهيل قراءته في حال حدوث مشكلة أخرى
                    string actualError = ex.InnerException?.InnerException?.Message ?? ex.Message;
                    return Json(new { success = false, message = "حدث خطأ في قاعدة البيانات: " + actualError });
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}