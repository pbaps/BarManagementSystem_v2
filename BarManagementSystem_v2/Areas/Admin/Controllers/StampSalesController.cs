using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class StampSalesController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // =========================================================================
        // 🛑 دالة الإصلاح الذاتي والمزامنة (إرجاع الطوابع غير المباعة لعهدة المتعهد)
        // =========================================================================
        private void FixStampsForContractor(int contractorId)
        {
            try
            {
                db.Database.ExecuteSqlCommand(@"
                    UPDATE S
                    SET S.Status = N'مع المتعهد', S.ContractorId = SB_Issue.ContractorId
                    FROM Stamp S   -- 💡 التعديل هنا: Stamp بدلاً من Stamps
                    INNER JOIN StampBooks SB ON S.StampBookId = SB.Id
                    CROSS APPLY (
                        SELECT TOP 1 ContractorId 
                        FROM StampBookIssuances I 
                        WHERE I.StampBookId = SB.Id 
                        ORDER BY I.IssuanceDate DESC
                    ) SB_Issue
                    WHERE SB.Status = N'مع المتعهد' 
                      AND (S.Status = N'في المخزن' OR S.ContractorId IS NULL)
                      AND S.Status <> N'تم بيعه'
                      AND SB_Issue.ContractorId = {0}", contractorId);
            }
            catch { /* تجاهل الأخطاء الصامتة */ }
        }

        // =========================================================================
        // 1. واجهة تسجيل البيع (GET)
        // =========================================================================
        public ActionResult RecordSale()
        {
            if (!PermissionHelper.HasPermission("Financials_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var model = new RecordStampSaleViewModel();

            // تحديد ما إذا كان المستخدم الحالي هو متعهد (لتبسيط الشاشة له)
            bool isContractor = Session["UserTypeEng"] != null && Session["UserTypeEng"].ToString() == "Contractor";
            ViewBag.IsContractorUser = isContractor;

            if (isContractor)
            {
                // يجب أن تكون قد خزنت ContractorId في الجلسة عند دخول المتعهد
                if (Session["ContractorId"] == null)
                {
                    TempData["ErrorMessage"] = "عفواً، حسابك غير مرتبط بملف متعهد طوابع.";
                    return RedirectToAction("Index", "Home");
                }
                int contractorId = (int)Session["ContractorId"];
                model.ContractorId = contractorId;

                FixStampsForContractor(contractorId);

                // جلب الطوابع المتاحة للبيع
                model.AvailableStamps = db.Stamps
                    .Where(s => s.ContractorId == contractorId && s.Status == "مع المتعهد" && !db.StampSales.Any(ss => ss.StampId == s.Id))
                    .OrderBy(s => s.SerialNumber).Take(500).ToList();
            }
            else
            {
                // إذا كان موظف نقابة، نعرض له جميع المتعهدين الفعالين
                ViewBag.ContractorsList = new SelectList(db.StampContractors.Where(c => c.IsActive), "Id", "Name");
            }
            return View(model);
        }

        // =========================================================================
        // 2. معالجة وحفظ عملية البيع (POST) - 💡 الاحتساب الآلي 💡
        // =========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RecordSale(RecordStampSaleViewModel model)
        {
            if (!PermissionHelper.HasPermission("Financials_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            bool isContractor = Session["UserTypeEng"] != null && Session["UserTypeEng"].ToString() == "Contractor";
            ViewBag.IsContractorUser = isContractor;

            string currentUserId = Session["UserId"]?.ToString();
            string currentUserName = Session["FullName"]?.ToString() ?? "System";

            if (isContractor)
            {
                if (Session["ContractorId"] != null) model.ContractorId = (int)Session["ContractorId"];
                else return RedirectToAction("Login", "AdminLogin");
            }

            // دالة لإعادة تعبئة الشاشة في حال وجود خطأ
            Action DoRepopulate = () => {
                if (isContractor)
                    model.AvailableStamps = db.Stamps.Where(s => s.ContractorId == model.ContractorId && s.Status == "مع المتعهد" && !db.StampSales.Any(ss => ss.StampId == s.Id)).OrderBy(s => s.SerialNumber).Take(500).ToList();
                else
                    ViewBag.ContractorsList = new SelectList(db.StampContractors.Where(c => c.IsActive), "Id", "Name", model.ContractorId);
            };

            if (!ModelState.IsValid) { DoRepopulate(); return View(model); }

            // 1. جلب بيانات المحامي للتأكد من أنه فعال
            var lawyerFile = db.GraduateApplications.Include(g => g.ApplicationStatus).FirstOrDefault(g => g.Id == model.LawyerId);
            if (lawyerFile == null) { TempData["SweetError"] = "ملف المحامي غير موجود."; DoRepopulate(); return View(model); }

            long start, end;
            if (!long.TryParse(model.StartSerial, out start)) { TempData["SweetError"] = "الرقم التسلسلي للبداية غير صالح."; DoRepopulate(); return View(model); }
            end = string.IsNullOrWhiteSpace(model.EndSerial) ? start : long.Parse(model.EndSerial);

            FixStampsForContractor(model.ContractorId);

            // 2. جلب الطوابع المراد بيعها والتحقق من عدم بيعها مسبقاً
            var stampsToSell = db.Stamps
                .Where(s => s.SerialNumber >= start &&
                            s.SerialNumber <= end &&
                            s.ContractorId == model.ContractorId &&
                            s.Status == "مع المتعهد" &&
                            !db.StampSales.Any(ss => ss.StampId == s.Id)) // 🛑 الفلتر الأهم لمنع التكرار
                .ToList();

            if (!stampsToSell.Any()) { TempData["SweetError"] = "عفواً، لا توجد طوابع متاحة بهذا النطاق، أو أنها بيعت مسبقاً."; DoRepopulate(); return View(model); }

            // 3. 💡 جلب نسب التوزيع من إعدادات الرسوم 💡
            var stampFeeType = db.FeeTypes.FirstOrDefault(f => f.Name.Contains("طوابع"));
            decimal lPer = stampFeeType?.LawyerPercentage ?? 0.40m; // افتراضي 40% إذا لم يتم إدخالها
            decimal bPer = stampFeeType?.BarSharePercentage ?? 0.60m; // افتراضي 60%

            // 4. عملية الحفظ الآمنة (Transaction)
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    decimal totalBarShareForThisSale = 0; // 💡 تجميع قيمة الطوابع

                    foreach (var stamp in stampsToSell)
                    {
                        var sale = new StampSale
                        {
                            StampId = stamp.Id,
                            ContractorId = model.ContractorId,
                            SaleDate = DateTime.Now,
                            GraduateApplicationId = lawyerFile.Id,
                            LawyerMembershipId = lawyerFile.MembershipId,
                            LawyerName = lawyerFile.ArabicName,
                            LawyerBankName = lawyerFile.BankName,
                            LawyerBankBranch = lawyerFile.BankBranch,
                            LawyerAccountNumber = lawyerFile.AccountNumber,
                            LawyerIban = lawyerFile.Iban,
                            StampValue = stamp.Value,
                            AmountToLawyer = stamp.Value * lPer,
                            AmountToBar = stamp.Value * bPer,
                            IsPaidToLawyer = false,
                            IsOnHold = false,
                            RecordedByUserId = currentUserId,
                            RecordedByUserName = currentUserName
                        };
                        db.StampSales.Add(sale);

                        // تحديث حالة الطابع الأصلي
                        stamp.Status = "تم بيعه";
                        stamp.SoldToLawyerId = lawyerFile.Id;
                        stamp.DateSold = DateTime.Now;
                        db.Entry(stamp).State = EntityState.Modified;

                        totalBarShareForThisSale += sale.AmountToBar; // 💡 جمع حصة النقابة
                    }

                    // 💡 السحر المحاسبي: تسجيل حصة النقابة كمديونية على المحامي في صندوقه
                    if (totalBarShareForThisSale > 0)
                    {
                        db.AdvocateLedgers.Add(new AdvocateLedger
                        {
                            AdvocateId = lawyerFile.Id,
                            TransactionDate = DateTime.Now,
                            TransactionType = "طوابع مستلمة",
                            Debit = totalBarShareForThisSale, // (عليه) حصة النقابة من الطوابع التي استلمها
                            Credit = 0,
                            Description = $"استلام طوابع ({stampsToSell.Count} طابع) من المتعهد. (رقم البداية: {start})",
                            ReferenceNumber = $"S-{start}-{end}",
                            CreatedBy = currentUserName
                        });
                    }

                    db.SaveChanges(); // حفظ المبيعات وتحديث الطوابع وصندوق المحامي معاً
                    transaction.Commit();

                    AuditService.LogAction("تسجيل بيع طوابع", "StampSales", $"تم بيع {stampsToSell.Count} طوابع للمحامي {lawyerFile.ArabicName} (من: {start} إلى: {end})");
                    TempData["SweetSuccess"] = $"تم تسجيل بيع {stampsToSell.Count} طابع بنجاح وإضافة المديونية لملف المحامي.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["SweetError"] = "حدث خطأ أثناء الحفظ، تم التراجع عن العملية. التفاصيل: " + ex.Message;
                    DoRepopulate();
                    return View(model);
                }
            }
            return RedirectToAction("RecordSale");
        }

        // =========================================================================
        // 3. AJAX: البحث والتحقق من المحامي
        // =========================================================================
        [HttpPost]
        public JsonResult CheckLawyer(string searchKey)
        {
            var lawyer = db.GraduateApplications.Include(g => g.ApplicationStatus)
                .FirstOrDefault(g => g.MembershipId == searchKey || g.ArabicName.Contains(searchKey));

            if (lawyer == null) return Json(new { success = false });

            // يمكنك تخصيص دالة التحقق من فعالية المحامي حسب نظامك الجديد
            bool isPracticing = lawyer.ApplicationStatus != null && lawyer.ApplicationStatus.Name == "محامي مزاول";

            return Json(new
            {
                success = true,
                lawyerId = lawyer.Id,
                lawyerName = lawyer.ArabicName,
                isPracticing = isPracticing,
                lawyerBankName = lawyer.BankName,
                lawyerBankBranch = lawyer.BankBranch
            });
        }

        // =========================================================================
        // 4. AJAX: جلب طوابع المتعهد
        // =========================================================================
        [HttpGet]
        public JsonResult GetContractorStamps(int contractorId)
        {
            FixStampsForContractor(contractorId);

            var data = db.Stamps
                .Where(s => s.ContractorId == contractorId && s.Status == "مع المتعهد" && !db.StampSales.Any(ss => ss.StampId == s.Id))
                .OrderBy(s => s.SerialNumber)
                .Select(s => new { s.SerialNumber, s.Value })
                .Take(500) // جلب أول 500 طابع لتخفيف الحمل على المتصفح
                .ToList();

            return Json(data, JsonRequestBehavior.AllowGet);
        }

        // =========================================================================
        // 5. تقرير حركة مبيعات الطوابع (Report)
        // =========================================================================
        public ActionResult SalesReport(DateTime? fromDate, DateTime? toDate, int? contractorId)
        {
            if (!PermissionHelper.HasPermission("Stamps_Sales") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            // إعداد القيم الافتراضية للتواريخ (بداية الشهر الحالي)
            if (!fromDate.HasValue) fromDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            if (!toDate.HasValue) toDate = DateTime.Now;

            var query = db.StampSales.Include(s => s.Contractor).Include(s => s.Stamp).AsQueryable();

            // إضافة يوم لنهاية التاريخ ليشمل اليوم المختار كاملاً
            var actualToDate = toDate.Value.Date.AddDays(1);
            query = query.Where(s => s.SaleDate >= fromDate.Value && s.SaleDate < actualToDate);

            if (contractorId.HasValue)
            {
                query = query.Where(s => s.ContractorId == contractorId.Value);
            }

            // إذا كان المستخدم الحالي "متعهد"، نفرض عليه رؤية مبيعاته فقط
            bool isContractorUser = Session["UserTypeEng"] != null && Session["UserTypeEng"].ToString() == "Contractor";

            if (isContractorUser && Session["ContractorId"] != null)
            {
                int myId = (int)Session["ContractorId"];
                query = query.Where(s => s.ContractorId == myId);
                contractorId = myId;
            }

            var salesData = query.OrderByDescending(s => s.SaleDate)
                .Select(s => new StampSaleItemDto
                {
                    SaleDate = s.SaleDate,
                    ContractorName = s.Contractor.Name,
                    LawyerName = s.LawyerName,
                    SerialNumber = s.Stamp.SerialNumber, // تم استدعاؤه بشكل آمن
                    Value = s.StampValue,
                    LawyerShare = s.AmountToLawyer,
                    BarShare = s.AmountToBar
                }).ToList();

            var model = new StampSalesReportViewModel
            {
                FromDate = fromDate,
                ToDate = toDate,
                ContractorId = contractorId,
                Sales = salesData,
                TotalQuantity = salesData.Count,
                TotalValue = salesData.Sum(s => s.Value),
                TotalLawyerShare = salesData.Sum(s => s.LawyerShare),
                TotalBarShare = salesData.Sum(s => s.BarShare)
            };

            if (!isContractorUser)
            {
                ViewBag.ContractorsList = new SelectList(db.StampContractors.Where(c => c.IsActive), "Id", "Name", contractorId);
            }

            return View(model);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}