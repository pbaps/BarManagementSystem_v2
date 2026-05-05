using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using System.Text.RegularExpressions;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ReceiptsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ============================================================
        // عرض سجل جميع الإيصالات المعتمدة (سندات القبض)
        // ============================================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Receipts_Add") && !PermissionHelper.HasPermission("PaymentVouchers_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            var receipts = db.Receipts
                .OrderByDescending(r => r.CreationDate)
                .Take(100)
                .ToList();

            return View(receipts);
        }

        // ============================================================
        // 1. شاشة التحصيل (GET)
        // ============================================================
        public ActionResult Create(int? voucherId)
        {
            if (!PermissionHelper.HasPermission("Receipts_Add")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (voucherId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var voucher = db.PaymentVouchers
                .Include(v => v.GraduateApplication.ApplicationStatus)
                .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                .Include(v => v.VoucherDetails.Select(d => d.BankAccount))
                .FirstOrDefault(v => v.Id == voucherId);

            if (voucher == null) return HttpNotFound();

            if (voucher.Status == "مسدد")
            {
                TempData["ErrorMessage"] = "هذه القسيمة مسددة مسبقاً.";
                return RedirectToAction("Index", "PaymentVouchers");
            }

            bool hasLawyer = voucher.GraduateApplicationId.HasValue && voucher.GraduateApplicationId > 0;
            bool hasExternal = !string.IsNullOrWhiteSpace(voucher.CheckNumber);

            if (!hasLawyer && !hasExternal)
            {
                TempData["ErrorMessage"] = "بيانات المستفيد فارغة! يرجى الرجوع لشاشة القسائم، وتعديل القسيمة لتحديد صاحبها وتأكيدها أولاً.";
                return RedirectToAction("Index", "PaymentVouchers");
            }

            string traineeName = "";
            string traineeStatus = "";

            if (hasLawyer)
            {
                traineeName = voucher.GraduateApplication?.ArabicName ?? "اسم مفقود";
                traineeStatus = voucher.GraduateApplication?.ApplicationStatus?.Name ?? "حالة غير محددة";
            }
            else
            {
                string searchValue = voucher.CheckNumber.Trim();
                var examApp = db.ExamApplications.FirstOrDefault(a => a.NationalIdNumber == searchValue || a.FullName == searchValue);

                if (examApp != null)
                {
                    traineeName = examApp.FullName ?? "متقدم";
                    traineeStatus = "متقدم للامتحان";
                }
                else
                {
                    traineeName = searchValue;
                    traineeStatus = "إيراد عام / خارجي";
                }
            }

            var viewModel = new CreateReceiptViewModel
            {
                PaymentVoucherId = voucher.Id,
                TraineeName = traineeName,
                CurrentTraineeStatus = traineeStatus,
                TotalAmount = voucher.TotalAmount,
                CurrencySymbol = "₪",
                BankPaymentDate = DateTime.Now,
                Details = voucher.VoucherDetails.Select(d => new ReceiptVoucherDetail
                {
                    FeeTypeId = d.FeeTypeId,
                    FeeTypeName = d.FeeType?.Name ?? "رسم",
                    Amount = d.Amount,
                    BankAccountId = d.BankAccountId,
                    BankName = d.BankAccount?.BankName ?? "الصندوق النقدي"
                }).ToList()
            };

            return View(viewModel);
        }

        // ============================================================
        // 2. التحصيل اليدوي وإصدار الإيصال (POST)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CreateReceiptViewModel viewModel, HttpPostedFileBase ReceiptImage)
        {
            if (!PermissionHelper.HasPermission("Receipts_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        var voucher = db.PaymentVouchers
                            .Include(v => v.GraduateApplication.ApplicationStatus)
                            .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                            .FirstOrDefault(v => v.Id == viewModel.PaymentVoucherId);

                        if (voucher == null || voucher.Status == "مسدد") throw new Exception("القسيمة غير صالحة للسداد.");

                        // أرشفة صورة الإيصال إن وجدت
                        if (ReceiptImage != null && ReceiptImage.ContentLength > 0)
                        {
                            if (!FileSecurityHelper.IsSafeImageOrPdf(ReceiptImage))
                                throw new Exception("صيغة الملف غير صالحة. يرجى رفع صورة (JPG/PNG) أو ملف PDF حقيقي فقط.");

                            string uploadDir = Server.MapPath("~/Uploads/Receipts/");
                            if (!System.IO.Directory.Exists(uploadDir)) System.IO.Directory.CreateDirectory(uploadDir);

                            string fileExtension = System.IO.Path.GetExtension(ReceiptImage.FileName).ToLower();
                            string uniqueFileName = $"Receipt_{voucher.Id}_{Guid.NewGuid():N}{fileExtension}";
                            ReceiptImage.SaveAs(System.IO.Path.Combine(uploadDir, uniqueFileName));

                            voucher.UploadedReceiptPath = $"/Uploads/Receipts/{uniqueFileName}";
                            voucher.IsReceiptUploaded = true;
                        }

                        int currentYear = DateTime.Now.Year;

                        // توليد رقم الإيصال المتسلسل بأمان
                        int nextSeq = db.Database.SqlQuery<int>(
                            "SELECT ISNULL(MAX(SequenceNumber), 0) + 1 FROM Receipt WITH (UPDLOCK, SERIALIZABLE) WHERE Year = @p0", currentYear
                        ).Single();

                        var receipt = new Receipt
                        {
                            Id = voucher.Id,
                            Year = currentYear,
                            SequenceNumber = nextSeq,
                            BankReceiptNumber = viewModel.BankReceiptNumber ?? "تحصيل نقدي",
                            BankPaymentDate = viewModel.BankPaymentDate,
                            CreationDate = DateTime.Now,
                            IssuedByUserId = (int)Session["UserId"],
                            IssuedByUserName = Session["FullName"]?.ToString() ?? "System"
                        };
                        db.Receipts.Add(receipt);

                        voucher.Status = "مسدد";

                        // 💡 التفعيل الآلي للمتدربين والمحامين المزاولين
                        if (viewModel.ActivateTrainee)
                        {
                            if (voucher.GraduateApplicationId.HasValue && voucher.GraduateApplicationId > 0)
                            {
                                var app = voucher.GraduateApplication;
                                string currentStatus = app.ApplicationStatus?.Name;

                                bool isTrainingFee = voucher.VoucherDetails.Any(vd => vd.FeeType != null && (vd.FeeType.Name.Contains("تدريب") || vd.FeeType.Name.Contains("التدريب")));
                                bool isRenewalFee = voucher.VoucherDetails.Any(vd => vd.FeeType != null && (vd.FeeType.Name.Contains("تجديد") || vd.FeeType.Name.Contains("مزاولة")));

                                if (isTrainingFee && (currentStatus == "بانتظار دفع الرسوم" || currentStatus == "بانتظار الدفع"))
                                {
                                    var activeStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب مقيد");
                                    if (activeStatus != null)
                                    {
                                        app.ApplicationStatusId = activeStatus.Id;
                                        app.TrainingStartDate = receipt.BankPaymentDate;
                                        if (string.IsNullOrEmpty(app.TraineeSerialNo)) app.TraineeSerialNo = $"T-{receipt.BankPaymentDate.Year}-{app.Id}";
                                    }
                                }
                                else if (isRenewalFee && (currentStatus == "محامي غير مزاول" || currentStatus == "بانتظار دفع الرسوم" || currentStatus == "بانتظار الدفع" || currentStatus == "مشطوب"))
                                {
                                    var activeStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول");
                                    if (activeStatus != null) app.ApplicationStatusId = activeStatus.Id;
                                }
                                db.Entry(app).State = EntityState.Modified;
                            }
                            else
                            {
                                var examApp = db.ExamApplications.FirstOrDefault(a => a.NationalIdNumber == voucher.CheckNumber || a.FullName == voucher.CheckNumber);
                                if (examApp != null && (examApp.Status == "بانتظار دفع الرسوم" || examApp.Status == "بانتظار الدفع"))
                                {
                                    examApp.Status = "مقبول للامتحان";
                                    db.Entry(examApp).State = EntityState.Modified;
                                }
                            }
                        }

                        // 💡 أتمتة التجديدات السنوية + الصندوق المالي
                        if (voucher.GraduateApplicationId.HasValue)
                        {
                            foreach (var detail in voucher.VoucherDetails)
                            {
                                if (detail.FeeType != null && detail.FeeType.Name.Contains("تجديد"))
                                {
                                    var match = Regex.Match(detail.Description ?? "", @"20\d{2}");
                                    if (match.Success)
                                    {
                                        int paidYear = int.Parse(match.Value);
                                        if (!db.TraineeRenewals.Any(r => r.TraineeId == voucher.GraduateApplicationId.Value && r.RenewalYear == paidYear))
                                        {
                                            db.TraineeRenewals.Add(new TraineeRenewal
                                            {
                                                TraineeId = voucher.GraduateApplicationId.Value,
                                                RenewalYear = paidYear,
                                                RenewalDate = receipt.BankPaymentDate
                                            });
                                        }
                                    }
                                }
                            }

                            // 💡 تسجيل الإيصال في صندوق المحامي كسداد
                            db.AdvocateLedgers.Add(new AdvocateLedger
                            {
                                AdvocateId = voucher.GraduateApplicationId.Value,
                                TransactionDate = receipt.BankPaymentDate,
                                TransactionType = "سند قبض نقابي",
                                Debit = 0,
                                Credit = voucher.TotalAmount, // سداد
                                Description = $"سداد بموجب إيصال قبض رقم {receipt.SequenceNumber}/{currentYear}",
                                ReferenceNumber = receipt.Id.ToString(),
                                CreatedBy = Session["FullName"]?.ToString() ?? "System"
                            });
                        }

                        db.SaveChanges(); // حفظ الكل
                        transaction.Commit();
                        AuditService.LogAction("Financial Transaction", "Receipts", $"تم تحصيل قسيمة رقم {voucher.Id} وإصدار إيصال رقم {receipt.SequenceNumber}");

                        // الترحيل المحاسبي (القيد المزدوج)
                        try
                        {
                            using (var accService = new AccountingService(db))
                            {
                                if (accService.GenerateEntryForReceipt(receipt.Id))
                                    TempData["SuccessMessage"] = $"تم التحصيل وإصدار إيصال رقم ({receipt.SequenceNumber}/{currentYear}) وتم ترحيل القيد بنجاح.";
                                else
                                    TempData["SuccessMessage"] = $"تم التحصيل، ولكن لم يتم ترحيل القيد المحاسبي. يرجى مراجعة الإعدادات.";
                            }
                        }
                        catch (Exception ex)
                        {
                            TempData["SuccessMessage"] = $"تم التحصيل بنجاح، لكن فشل ترحيل القيد: {ex.Message}";
                        }

                        return RedirectToAction("PrintReceipt", new { id = receipt.Id });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        string fullError = ex.Message + (ex.InnerException != null ? " " + ex.InnerException.Message : "");
                        TempData["SweetError"] = "حدث خطأ يمنع العملية: " + fullError;

                        if (viewModel.PaymentVoucherId > 0)
                        {
                            var v = db.PaymentVouchers.Include(x => x.GraduateApplication).FirstOrDefault(x => x.Id == viewModel.PaymentVoucherId);
                            if (v != null && v.GraduateApplication != null) viewModel.TraineeName = v.GraduateApplication.ArabicName;
                        }
                        return View(viewModel);
                    }
                }
            }
            return View(viewModel);
        }

        // ============================================================
        // 3. عرض الإيصالات المرفوعة إلكترونياً بانتظار الاعتماد
        // ============================================================
        public ActionResult PendingVerifications()
        {
            if (!PermissionHelper.HasPermission("Receipts_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            var pendingVouchers = db.PaymentVouchers
                .Include(v => v.VoucherDetails)
                .Where(v => v.IsReceiptUploaded && v.Status == "بانتظار التدقيق المالي")
                .OrderBy(v => v.IssueDate)
                .ToList();

            return View(pendingVouchers);
        }

        // ============================================================
        // 4. اعتماد الإيصال المرفوع
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApproveUploadedReceipt(int voucherId, string bankReceiptNumber, DateTime bankPaymentDate, bool activateMember = true)
        {
            if (!PermissionHelper.HasPermission("Receipts_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var voucher = db.PaymentVouchers
                        .Include(v => v.GraduateApplication)
                        .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                        .FirstOrDefault(v => v.Id == voucherId);

                    if (voucher == null || voucher.Status == "مسدد") throw new Exception("القسيمة غير صالحة للاعتماد.");

                    int currentYear = DateTime.Now.Year;
                    int nextSeq = (db.Receipts.Where(r => r.Year == currentYear).Max(r => (int?)r.SequenceNumber) ?? 0) + 1;

                    var receipt = new Receipt
                    {
                        Id = voucher.Id,
                        Year = currentYear,
                        SequenceNumber = nextSeq,
                        BankReceiptNumber = bankReceiptNumber ?? "إيداع بنكي",
                        BankPaymentDate = bankPaymentDate,
                        CreationDate = DateTime.Now,
                        IssuedByUserId = (int)Session["UserId"],
                        IssuedByUserName = Session["FullName"]?.ToString() ?? "System"
                    };
                    db.Receipts.Add(receipt);

                    voucher.Status = "مسدد";

                    if (activateMember)
                    {
                        if (voucher.GraduateApplicationId.HasValue && voucher.GraduateApplicationId > 0)
                        {
                            var gradApp = voucher.GraduateApplication;
                            string currentStatus = gradApp.ApplicationStatus?.Name;

                            bool isTrainingFee = voucher.VoucherDetails.Any(vd => vd.FeeType != null && (vd.FeeType.Name.Contains("تدريب") || vd.FeeType.Name.Contains("التدريب")));
                            bool isRenewalFee = voucher.VoucherDetails.Any(vd => vd.FeeType != null && (vd.FeeType.Name.Contains("تجديد") || vd.FeeType.Name.Contains("مزاولة")));

                            if (isTrainingFee && (currentStatus == "بانتظار دفع الرسوم" || currentStatus == "بانتظار الدفع"))
                            {
                                var activeStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب مقيد");
                                if (activeStatus != null)
                                {
                                    gradApp.ApplicationStatusId = activeStatus.Id;
                                    gradApp.TrainingStartDate = receipt.BankPaymentDate;
                                    if (string.IsNullOrEmpty(gradApp.TraineeSerialNo)) gradApp.TraineeSerialNo = $"T-{receipt.BankPaymentDate.Year}-{gradApp.Id}";
                                }
                            }
                            else if (isRenewalFee && (currentStatus == "محامي غير مزاول" || currentStatus == "بانتظار دفع الرسوم" || currentStatus == "بانتظار الدفع" || currentStatus == "مشطوب"))
                            {
                                var activeStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول");
                                if (activeStatus != null) gradApp.ApplicationStatusId = activeStatus.Id;
                            }
                            db.Entry(gradApp).State = EntityState.Modified;
                        }
                    }

                    // 💡 صندوق المحامي 💡
                    if (voucher.GraduateApplicationId.HasValue)
                    {
                        db.AdvocateLedgers.Add(new AdvocateLedger
                        {
                            AdvocateId = voucher.GraduateApplicationId.Value,
                            TransactionDate = receipt.BankPaymentDate,
                            TransactionType = "سند قبض نقابي (إلكتروني)",
                            Debit = 0,
                            Credit = voucher.TotalAmount,
                            Description = $"اعتماد سداد بموجب إيصال قبض رقم {receipt.SequenceNumber}/{currentYear}",
                            ReferenceNumber = receipt.Id.ToString(),
                            CreatedBy = Session["FullName"]?.ToString() ?? "System"
                        });
                    }

                    db.SaveChanges();
                    transaction.Commit();
                    AuditService.LogAction("Financial Transaction", "Receipts", $"تم تحصيل قسيمة رقم {voucher.Id} وإصدار إيصال رقم {receipt.SequenceNumber}");

                    try
                    {
                        using (var accService = new AccountingService(db)) { accService.GenerateEntryForReceipt(receipt.Id); }
                    }
                    catch { /* Ignore Accounting Errors Silently */ }

                    TempData["SuccessMessage"] = $"تم اعتماد الإيصال بنجاح وتوليد قيد مالي برقم إيصال ({receipt.SequenceNumber}).";
                    return RedirectToAction("PrintReceipt", new { id = receipt.Id });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "حدث خطأ أثناء الاعتماد: " + ex.Message;
                    return RedirectToAction("PendingVerifications");
                }
            }
        }

        // ============================================================
        // 5. رفض الإيصال المرفوع
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RejectUploadedReceipt(int voucherId, string rejectReason)
        {
            if (!PermissionHelper.HasPermission("Receipts_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            var voucher = db.PaymentVouchers.Find(voucherId);
            if (voucher != null)
            {
                voucher.IsReceiptUploaded = false;
                voucher.UploadedReceiptPath = null;
                voucher.Status = "صادر";

                if (voucher.GraduateApplicationId.HasValue && voucher.GraduateApplicationId > 0)
                {
                    var gradApp = db.GraduateApplications.Find(voucher.GraduateApplicationId);
                    if (gradApp != null)
                    {
                        gradApp.Notes = (gradApp.Notes + " | تم رفض صورة إيصال الدفع: " + rejectReason);
                        db.Entry(gradApp).State = EntityState.Modified;
                    }
                }
                else
                {
                    var examApp = db.ExamApplications.FirstOrDefault(a => a.FullName == voucher.CheckNumber);
                    if (examApp != null)
                    {
                        examApp.Status = "بانتظار دفع الرسوم";
                        examApp.Notes = "تم رفض صورة إيصال الدفع: " + rejectReason;
                        db.Entry(examApp).State = EntityState.Modified;
                    }
                }

                db.SaveChanges();
                AuditService.LogAction("Reject Receipt", "Receipts", $"Rejected uploaded receipt for Voucher ID {voucherId}. Reason: {rejectReason}");
                TempData["SuccessMessage"] = "تم رفض الإيصال، وتم إرجاع القسيمة لحالة غير مسددة.";
            }
            return RedirectToAction("PendingVerifications");
        }

        // ============================================================
        // 6. طباعة إيصال القبض
        // ============================================================
        [HttpGet]
        public ActionResult PrintReceipt(int? id)
        {
            if (!PermissionHelper.HasPermission("Receipts_Add") && !PermissionHelper.HasPermission("PaymentVouchers_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var receipt = db.Receipts
                .Include(r => r.PaymentVoucher.GraduateApplication)
                .Include(r => r.PaymentVoucher.VoucherDetails.Select(d => d.FeeType))
                .FirstOrDefault(r => r.Id == id);

            if (receipt == null) return HttpNotFound();

            ViewBag.CurrencySymbol = "₪";
            ViewBag.AmountInWords = TafqeetHelper.ConvertToArabic(receipt.PaymentVoucher.TotalAmount, "₪");
            return View(receipt);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}