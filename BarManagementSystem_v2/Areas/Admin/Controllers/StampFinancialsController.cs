using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class StampFinancialsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public StampFinancialsController()
        {
            // مطلوب لتشغيل مكتبة EPPlus الخاصة بإنشاء ملفات Excel
         ///   ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        // =========================================================================
        // دالة مساعدة: جلب الحصص الجاهزة للدفع (غير المسددة للبنك وغير المحجوزة)
        // =========================================================================
        private IQueryable<StampSale> GetPendingSharesQuery()
        {
            return db.StampSales
                .Include(d => d.Lawyer)
                .Where(d => d.GraduateApplicationId.HasValue &&
                            d.IsPaidToLawyer == false &&
                            d.IsOnHold == false);
        }

        // =========================================================================
        // 1. التقرير الرئيسي وتجميع حصص المحامين
        // =========================================================================
        public ActionResult Index(DateTime? from, DateTime? to)
        {
            if (!PermissionHelper.HasPermission("Stamps_Financials") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var query = GetPendingSharesQuery();

            if (from.HasValue) query = query.Where(d => d.SaleDate >= from.Value);
            if (to.HasValue)
            {
                var toDate = to.Value.AddDays(1);
                query = query.Where(d => d.SaleDate < toDate);
            }

            var pendingShares = query.ToList();

            var groupedShares = pendingShares
                .GroupBy(d => d.Lawyer)
                .Select(group => new LawyerStampShareViewModel
                {
                    LawyerId = group.Key.Id,
                    LawyerName = group.Key.ArabicName,
                    IdentificationNumber = group.Key.NationalIdNumber,
                    BankName = group.Key.BankName,
                    BankBranch = group.Key.BankBranch,
                    AccountNumber = group.Key.AccountNumber,
                    Iban = group.Key.Iban,
                    TotalAmount = group.Sum(d => d.AmountToLawyer),
                    TransactionCount = group.Count()
                })
                .OrderByDescending(x => x.TotalAmount)
                .ToList();

            ViewBag.FromDate = from?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = to?.ToString("yyyy-MM-dd");

            // تمرير مسار ملف التقرير إذا تم إنشاؤه للتو
            ViewBag.ReportUrl = TempData["ReportUrl"];

            return View(groupedShares);
        }

        // =========================================================================
        // 2. تأكيد الإرسال للبنك (وإنشاء ملف Excel)
        // =========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmTransfer(List<int> selectedLawyerIds, DateTime? from, DateTime? to)
        {
            if (!PermissionHelper.HasPermission("Stamps_Financials") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var fromDateStr = from?.ToString("yyyy-MM-dd");
            var toDateStr = to?.ToString("yyyy-MM-dd");

            if (selectedLawyerIds == null || !selectedLawyerIds.Any())
            {
                TempData["SweetError"] = "الرجاء تحديد محامي واحد على الأقل لتأكيد الدفع.";
                return RedirectToAction("Index", new { from = fromDateStr, to = toDateStr });
            }

            // 1. جلب الحصص المحددة
            var query = GetPendingSharesQuery().Where(d => selectedLawyerIds.Contains(d.GraduateApplicationId.Value));
            if (from.HasValue) query = query.Where(d => d.SaleDate >= from.Value);
            if (to.HasValue)
            {
                var toDate = to.Value.AddDays(1);
                query = query.Where(d => d.SaleDate < toDate);
            }

            var sharesToUpdate = query.ToList();

            if (!sharesToUpdate.Any())
            {
                TempData["SweetError"] = "لم يتم العثور على حصص جاهزة للدفع ضمن التحديد.";
                return RedirectToAction("Index", new { from = fromDateStr, to = toDateStr });
            }

            // 2. تجميع البيانات لملف البنك
            var groupedSharesForReport = sharesToUpdate
                .GroupBy(d => d.Lawyer)
                .Select(group => new LawyerStampShareViewModel
                {
                    LawyerName = group.Key.ArabicName,
                    IdentificationNumber = group.Key.NationalIdNumber,
                    BankName = group.Key.BankName,
                    BankBranch = group.Key.BankBranch,
                    AccountNumber = group.Key.AccountNumber,
                    Iban = group.Key.Iban,
                    TotalAmount = group.Sum(d => d.AmountToLawyer),
                    TransactionCount = group.Count()
                })
                .OrderBy(x => x.LawyerName)
                .ToList();

            // 3. إنشاء وتنسيق ملف Excel
            byte[] fileBytes;
            string fileName = $"BankTransfer_Stamps_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("كشف تحويلات البنك");
                worksheet.View.RightToLeft = true;

                worksheet.Cells[1, 1].Value = "اسم المحامي المعتمد";
                worksheet.Cells[1, 2].Value = "رقم الهوية/الوطني";
                worksheet.Cells[1, 3].Value = "اسم البنك";
                worksheet.Cells[1, 4].Value = "فرع البنك";
                worksheet.Cells[1, 5].Value = "رقم الحساب";
                worksheet.Cells[1, 6].Value = "رقم الآيبان IBAN";
                worksheet.Cells[1, 7].Value = "المبلغ المحول";
                worksheet.Cells[1, 8].Value = "العملة";
                worksheet.Cells[1, 9].Value = "عدد الطوابع المباعة";

                using (var range = worksheet.Cells["A1:I1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightSteelBlue);
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                int row = 2;
                foreach (var item in groupedSharesForReport)
                {
                    worksheet.Cells[row, 1].Value = item.LawyerName;
                    worksheet.Cells[row, 2].Value = item.IdentificationNumber;
                    worksheet.Cells[row, 3].Value = item.BankName;
                    worksheet.Cells[row, 4].Value = item.BankBranch;
                    worksheet.Cells[row, 5].Value = item.AccountNumber;
                    worksheet.Cells[row, 6].Value = item.Iban;
                    worksheet.Cells[row, 7].Value = item.TotalAmount;
                    worksheet.Cells[row, 8].Value = "ILS";
                    worksheet.Cells[row, 9].Value = item.TransactionCount;
                    worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                    row++;
                }

                worksheet.Cells[row, 6].Value = "الإجمالي العام";
                worksheet.Cells[row, 7].Formula = $"SUM(G2:G{row - 1})";
                worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                worksheet.Cells[$"A{row}:I{row}"].Style.Font.Bold = true;

                worksheet.Cells.AutoFitColumns();
                fileBytes = package.GetAsByteArray();
            }

            // 4. حفظ الملف مؤقتاً في السيرفر
            string tempPath = Server.MapPath("~/Uploads/TempReports/");
            if (!Directory.Exists(tempPath)) Directory.CreateDirectory(tempPath);
            string filePath = Path.Combine(tempPath, fileName);
            System.IO.File.WriteAllBytes(filePath, fileBytes);

            // 5. تحديث حالة المبيعات إلى (تم الدفع)
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    foreach (var share in sharesToUpdate)
                    {
                        share.IsPaidToLawyer = true;
                        share.BankSendDate = DateTime.Now;
                        db.Entry(share).State = EntityState.Modified;
                    }
                    db.SaveChanges();
                    transaction.Commit();

                    AuditService.LogAction("Bank Transfer Stamps", "StampFinancials", $"تأكيد تسوية بنكية لـ {sharesToUpdate.Count} طابع، لعدد {groupedSharesForReport.Count} محامٍ.");

                    TempData["SweetSuccess"] = $"تم تأكيد الإرسال لـ ({sharesToUpdate.Count}) طابع بنجاح، وتجهيز الكشف البنكي.";
                    TempData["ReportUrl"] = Url.Action("DownloadReport", new { fileName = fileName });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["SweetError"] = "حدث خطأ أثناء حفظ التسوية: " + ex.Message;
                }
            }

            return RedirectToAction("Index", new { from = fromDateStr, to = toDateStr });
        }

        // =========================================================================
        // 3. تصدير كشف معاينة Excel (بدون اعتماد التسوية)
        // =========================================================================
        public ActionResult ExportToExcel(DateTime? from, DateTime? to)
        {
            if (!PermissionHelper.HasPermission("Stamps_Financials") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var query = GetPendingSharesQuery();
            if (from.HasValue) query = query.Where(d => d.SaleDate >= from.Value);
            if (to.HasValue)
            {
                var toDate = to.Value.AddDays(1);
                query = query.Where(d => d.SaleDate < toDate);
            }

            var groupedShares = query.ToList()
                .GroupBy(d => d.Lawyer)
                .Select(group => new LawyerStampShareViewModel
                {
                    LawyerName = group.Key.ArabicName,
                    IdentificationNumber = group.Key.NationalIdNumber,
                    BankName = group.Key.BankName,
                    BankBranch = group.Key.BankBranch,
                    AccountNumber = group.Key.AccountNumber,
                    Iban = group.Key.Iban,
                    TotalAmount = group.Sum(d => d.AmountToLawyer),
                    TransactionCount = group.Count()
                })
                .OrderBy(x => x.LawyerName)
                .ToList();

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("مسودة حصص المحامين");
                worksheet.View.RightToLeft = true;

                worksheet.Cells[1, 1].Value = "اسم المحامي";
                worksheet.Cells[1, 2].Value = "رقم الهوية";
                worksheet.Cells[1, 3].Value = "البنك";
                worksheet.Cells[1, 4].Value = "الفرع";
                worksheet.Cells[1, 5].Value = "رقم الحساب";
                worksheet.Cells[1, 6].Value = "الآيبان";
                worksheet.Cells[1, 7].Value = "المبلغ";
                worksheet.Cells[1, 8].Value = "العملة";
                worksheet.Cells[1, 9].Value = "عدد الطوابع";

                using (var range = worksheet.Cells["A1:I1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightYellow);
                }

                int row = 2;
                foreach (var item in groupedShares)
                {
                    worksheet.Cells[row, 1].Value = item.LawyerName;
                    worksheet.Cells[row, 2].Value = item.IdentificationNumber;
                    worksheet.Cells[row, 3].Value = item.BankName;
                    worksheet.Cells[row, 4].Value = item.BankBranch;
                    worksheet.Cells[row, 5].Value = item.AccountNumber;
                    worksheet.Cells[row, 6].Value = item.Iban;
                    worksheet.Cells[row, 7].Value = item.TotalAmount;
                    worksheet.Cells[row, 8].Value = "₪";
                    worksheet.Cells[row, 9].Value = item.TransactionCount;
                    worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                    row++;
                }

                worksheet.Cells[row, 6].Value = "الإجمالي";
                worksheet.Cells[row, 7].Formula = $"SUM(G2:G{row - 1})";
                worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                worksheet.Cells[$"A{row}:I{row}"].Style.Font.Bold = true;

                worksheet.Cells.AutoFitColumns();

                var fileBytes = package.GetAsByteArray();
                string fileName = $"Draft_StampShares_{DateTime.Now:yyyy-MM-dd}.xlsx";
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }

        // =========================================================================
        // 4. تحميل تقرير تم اعتماده مسبقاً (من المجلد المؤقت)
        // =========================================================================
        [HttpGet]
        public ActionResult DownloadReport(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || !fileName.EndsWith(".xlsx") || fileName.Contains(".."))
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest, "اسم ملف غير صالح.");

            string tempPath = Server.MapPath("~/Uploads/TempReports/");
            string filePath = Path.Combine(tempPath, fileName);

            if (System.IO.File.Exists(filePath))
            {
                byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }

            TempData["SweetError"] = "عفواً، الملف غير موجود أو تم حذفه.";
            return RedirectToAction("History");
        }

        // =========================================================================
        // 5. الأرشيف والحصص المحجوزة
        // =========================================================================
        public ActionResult History(DateTime? from, DateTime? to)
        {
            if (!PermissionHelper.HasPermission("Stamps_Financials") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var query = db.StampSales
                .Include(d => d.Lawyer)
                .Where(d => d.GraduateApplicationId.HasValue && d.IsPaidToLawyer == true);

            if (from.HasValue) query = query.Where(d => d.BankSendDate >= from.Value);
            if (to.HasValue)
            {
                var toDate = to.Value.AddDays(1);
                query = query.Where(d => d.BankSendDate < toDate);
            }

            ViewBag.FromDate = from?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = to?.ToString("yyyy-MM-dd");

            return View(query.OrderByDescending(d => d.BankSendDate).ToList());
        }

        public ActionResult HeldShares(string searchString)
        {
            if (!PermissionHelper.HasPermission("Stamps_Financials") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var query = db.StampSales
                .Include(d => d.Lawyer)
                .Include(d => d.Stamp)
                .Where(d => d.GraduateApplicationId.HasValue && d.IsOnHold == true && d.IsPaidToLawyer == false);

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(d => d.Lawyer.ArabicName.Contains(searchString) ||
                                         d.Lawyer.NationalIdNumber.Contains(searchString) ||
                                         d.Stamp.SerialNumber.ToString().Contains(searchString));
            }

            ViewBag.CurrentSearch = searchString;
            return View(query.OrderBy(d => d.Lawyer.ArabicName).ToList());
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}