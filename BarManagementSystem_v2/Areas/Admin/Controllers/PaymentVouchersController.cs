using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class PaymentVouchersController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==================================================================
        // 1. الشاشة الرئيسية
        // ==================================================================
        public ActionResult Index(string status = "مسودة")
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.CurrentStatus = status;

            IQueryable<PaymentVoucher> query = db.PaymentVouchers.AsNoTracking()
                .Include(v => v.GraduateApplication);

            if (status == "صادر")
            {
                query = query.Where(v => v.Status == "صادر" || v.Status == "بانتظار الدفع" || v.Status == "بانتظار التدقيق المالي");
            }
            else
            {
                query = query.Where(v => v.Status == status);
            }

            var vouchers = query.OrderByDescending(v => v.IssueDate).ToList();

            ViewBag.DraftCount = db.PaymentVouchers.Count(v => v.Status == "مسودة");
            ViewBag.IssuedCount = db.PaymentVouchers.Count(v => v.Status == "صادر" || v.Status == "بانتظار الدفع" || v.Status == "بانتظار التدقيق المالي");
            ViewBag.PaidCount = db.PaymentVouchers.Count(v => v.Status == "مسدد");

            return View(vouchers);
        }

        // =========================================================
        // الاعتماد الفردي والجماعي
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApproveSingle(int id)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Edit"))
                return Json(new { success = false, message = "لا تملك صلاحية الاعتماد." });

            var voucher = db.PaymentVouchers.Find(id);
            if (voucher == null || voucher.Status != "مسودة")
                return Json(new { success = false, message = "القسيمة غير موجودة أو معتمدة مسبقاً." });

            voucher.Status = "صادر";
            voucher.IssueDate = DateTime.Now;
            db.Entry(voucher).State = EntityState.Modified;
            db.SaveChanges();

            return Json(new { success = true, message = "تم اعتماد القسيمة بنجاح، وستظهر الآن للمحامي." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApproveAllDrafts()
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Edit"))
                return Json(new { success = false, message = "لا تملك صلاحية الاعتماد الجماعي." });

            var drafts = db.PaymentVouchers.Where(v => v.Status == "مسودة").ToList();
            int count = 0;

            foreach (var voucher in drafts)
            {
                voucher.Status = "صادر";
                voucher.IssueDate = DateTime.Now;
                db.Entry(voucher).State = EntityState.Modified;
                count++;
            }

            if (count > 0)
            {
                db.SaveChanges();
                return Json(new { success = true, message = $"تم اعتماد {count} قسيمة دفعة واحدة بنجاح! 🎉" });
            }

            return Json(new { success = false, message = "لا توجد مسودات بانتظار الاعتماد." });
        }

        // ==================================================================
        // 2. شاشة إنشاء قسيمة دفع (مع فصل التجديدات السنوية آلياً)
        // ==================================================================
        [HttpGet]
        public ActionResult Create(int? id)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            var activeFees = db.FeeTypes.Include(f => f.BankAccount.Currency).Where(f => f.IsActive).ToList();
            int defaultBankId = db.BankAccounts.FirstOrDefault()?.Id ?? 1;

            var viewModel = new CreateVoucherViewModel
            {
                ExpiryDate = DateTime.Now.AddDays(7),
                PaymentMethod = "نقدي",
                Fees = new List<FeeSelection>()
            };

            if (id.HasValue)
            {
                var trainee = db.GraduateApplications.Include(a => a.ApplicationStatus).FirstOrDefault(a => a.Id == id);
                if (trainee != null)
                {
                    viewModel.GraduateApplicationId = trainee.Id;
                    viewModel.TraineeName = trainee.ArabicName;
                    viewModel.CurrentTraineeStatus = trainee.ApplicationStatus?.Name ?? "غير محدد";

                    // 1. حساب العمر
                    int age = 25;
                    if (trainee.BirthDate != null && trainee.BirthDate != DateTime.MinValue)
                    {
                        var today = DateTime.Today;
                        age = today.Year - trainee.BirthDate.Year;
                        if (trainee.BirthDate.Date > today.AddYears(-age)) age--;
                    }
                    string ageKeyword = age <= 30 ? "30" : age <= 40 ? "40" : age <= 50 ? "50" : age <= 60 ? "60" : "أكثر";

                    // 2. حساب سنوات التجديد المفقودة
                    List<int> pendingYears = new List<int>();

                    if (trainee.TrainingStartDate.HasValue)
                    {
                        int startYear = trainee.TrainingStartDate.Value.Year;
                        int currentYear = DateTime.Now.Year;
                        int? lastTrainingYearLimit = trainee.PracticeStartDate.HasValue
                                                        ? trainee.PracticeStartDate.Value.Year - 1
                                                        : currentYear;

                        // أ- فحص سنوات التدريب
                        for (int year = startYear + 1; year <= lastTrainingYearLimit; year++)
                        {
                            if (!IsYearPaid(trainee.Id, year, "التدريب"))
                            {
                                pendingYears.Add(year);
                            }
                        }

                        // ب- فحص سنوات المزاولة
                        if (trainee.PracticeStartDate.HasValue)
                        {
                            int practiceStart = trainee.PracticeStartDate.Value.Year;
                            for (int year = practiceStart; year <= currentYear; year++)
                            {
                                if (!IsYearPaid(trainee.Id, year, "المزاولة"))
                                {
                                    pendingYears.Add(year);
                                }
                            }
                        }
                    }

                    // 3. بناء قائمة الرسوم العادية
                    var baseRenewalFee = activeFees.FirstOrDefault(f => f.Name.Contains("تجديد رسوم التدريب") || f.Name.Contains("تجديد"));

                    foreach (var f in activeFees)
                    {
                        if (baseRenewalFee != null && f.Id == baseRenewalFee.Id) continue;

                        bool isSelected = false;

                        if (f.Name.Contains("انتماء") || f.Name.Contains("زمالة") || f.Name.Contains("تعاون") || f.Name.Contains("براءة ذمة") || f.Name.Contains("تجهيزات") || f.Name.Contains("مصاريف يمين"))
                            isSelected = true;

                        if (f.Name.Contains("تقاعد") && (age > 60 ? (f.Name.Contains("أكثر") || f.Name.Contains("فوق") || f.Name.Contains("61")) : f.Name.Contains(ageKeyword)))
                            isSelected = true;

                        decimal amount = f.DefaultAmount;
                        string feeName = f.Name;

                        if (f.Name.Contains("غرامة تأخير") && trainee.TrainingStartDate.HasValue)
                        {
                            double totalTrainingYears = (DateTime.Now - trainee.TrainingStartDate.Value).TotalDays / 365.25;
                            if (totalTrainingYears > 3)
                            {
                                int delayYears = (int)Math.Floor(totalTrainingYears - 3);
                                amount = f.DefaultAmount * delayYears;
                                feeName = $"{f.Name} (تأخير {delayYears} سنوات)";
                                isSelected = true;
                            }
                        }

                        viewModel.Fees.Add(new FeeSelection
                        {
                            FeeTypeId = f.Id,
                            FeeTypeName = feeName,
                            Amount = amount,
                            BankAccountId = f.BankAccountId > 0 ? f.BankAccountId : defaultBankId,
                            BankName = f.BankAccount?.BankName ?? "حساب افتراضي",
                            CurrencySymbol = f.BankAccount?.Currency?.Symbol ?? "₪",
                            IsSelected = isSelected
                        });
                    }

                    // 4. إضافة سطر مستقل لكل سنة تجديد مفقودة
                    if (baseRenewalFee != null)
                    {
                        foreach (var py in pendingYears)
                        {
                            string feeName;
                            if (trainee.PracticeStartDate.HasValue && py >= trainee.PracticeStartDate.Value.Year)
                            {
                                feeName = $"تجديد رسوم مزاولة عن عام {py}";
                            }
                            else
                            {
                                feeName = $"تجديد رسوم التدريب عن عام {py}";
                            }

                            viewModel.Fees.Add(new FeeSelection
                            {
                                FeeTypeId = baseRenewalFee.Id,
                                FeeTypeName = feeName,
                                Amount = baseRenewalFee.DefaultAmount,
                                BankAccountId = baseRenewalFee.BankAccountId > 0 ? baseRenewalFee.BankAccountId : defaultBankId,
                                BankName = baseRenewalFee.BankAccount?.BankName ?? "حساب افتراضي",
                                CurrencySymbol = baseRenewalFee.BankAccount?.Currency?.Symbol ?? "₪",
                                IsSelected = true
                            });
                        }
                    }
                }
            }
            else
            {
                viewModel.Fees = activeFees.Select(f => new FeeSelection
                {
                    FeeTypeId = f.Id,
                    FeeTypeName = f.Name,
                    Amount = f.DefaultAmount,
                    BankAccountId = f.BankAccountId > 0 ? f.BankAccountId : defaultBankId,
                    BankName = f.BankAccount?.BankName ?? "حساب افتراضي",
                    CurrencySymbol = f.BankAccount?.Currency?.Symbol ?? "₪",
                    IsSelected = false
                }).ToList();
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CreateVoucherViewModel model)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                var selectedFees = model.Fees.Where(f => f.IsSelected).ToList();
                if (!selectedFees.Any()) { ModelState.AddModelError("", "يجب اختيار رسم واحد على الأقل."); return View(model); }

                var voucher = new PaymentVoucher
                {
                    GraduateApplicationId = model.GraduateApplicationId,
                    IssueDate = DateTime.Now,
                    ExpiryDate = model.ExpiryDate,
                    Status = "صادر",
                    TotalAmount = selectedFees.Sum(f => f.Amount),
                    PaymentMethod = model.PaymentMethod,
                    IssuedByUserId = (int)Session["UserId"],
                    IssuedByUserName = Session["FullName"]?.ToString(),
                    CheckNumber = model.TraineeName
                };

                foreach (var fee in selectedFees)
                {
                    voucher.VoucherDetails.Add(new VoucherDetail { FeeTypeId = fee.FeeTypeId, Amount = fee.Amount, BankAccountId = fee.BankAccountId, Description = fee.FeeTypeName });
                }

                db.PaymentVouchers.Add(voucher);
                db.SaveChanges();

                var pendingOathRequest = db.OathRequests.FirstOrDefault(r =>
                    r.GraduateApplicationId == model.GraduateApplicationId &&
                    r.PaymentVoucherId == null &&
                    (r.Status == "بانتظار الدفع" || r.Status == "بانتظار تدقيق النقابة" || r.Status == "تمت المراجعة - بانتظار الدفع"));

                if (pendingOathRequest != null)
                {
                    pendingOathRequest.PaymentVoucherId = voucher.Id;
                    pendingOathRequest.Status = "بانتظار الدفع";
                    db.Entry(pendingOathRequest).State = EntityState.Modified;
                    db.SaveChanges();
                }

                TempData["SuccessMessage"] = "تم حفظ وإصدار القسيمة بنجاح.";
                TempData["AutoPrintVoucherId"] = voucher.Id;

                return RedirectToAction("Index");
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateOathVoucher(int graduateAppId)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            var app = db.GraduateApplications.Find(graduateAppId);
            if (app == null) return HttpNotFound();

            var existing = db.PaymentVouchers.FirstOrDefault(v => v.GraduateApplicationId == graduateAppId && v.Status != "ملغى" && v.VoucherDetails.Any(d => d.Description.Contains("أداء اليمين")));
            if (existing != null) { TempData["ErrorMessage"] = "يوجد قسيمة أداء يمين مسبقة."; return RedirectToAction("Details", "GraduateApplications", new { id = graduateAppId }); }

            var oathFeeType = db.FeeTypes.FirstOrDefault(f => f.Name.Contains("أداء اليمين"));
            if (oathFeeType == null) { TempData["ErrorMessage"] = "نوع رسم 'أداء اليمين' غير معرف."; return RedirectToAction("Details", "GraduateApplications", new { id = graduateAppId }); }

            var voucher = new PaymentVoucher
            {
                GraduateApplicationId = graduateAppId,
                IssueDate = DateTime.Now,
                ExpiryDate = DateTime.Now.AddDays(14),
                TotalAmount = oathFeeType.DefaultAmount,
                Status = "صادر",
                PaymentMethod = "نقدي",
                IssuedByUserId = (int)Session["UserId"],
                IssuedByUserName = Session["FullName"]?.ToString(),
                CheckNumber = app.ArabicName,
                VoucherDetails = new List<VoucherDetail> { new VoucherDetail { FeeTypeId = oathFeeType.Id, Amount = oathFeeType.DefaultAmount, BankAccountId = oathFeeType.BankAccountId, Description = $"رسوم أداء اليمين - {app.ArabicName}" } }
            };

            db.PaymentVouchers.Add(voucher);
            var nextStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "بانتظار دفع رسوم اليمين");
            if (nextStatus != null) { app.ApplicationStatusId = nextStatus.Id; db.Entry(app).State = EntityState.Modified; }

            db.SaveChanges();
            return RedirectToAction("PrintVoucher", new { id = voucher.Id });
        }

        public ActionResult ConfirmCashPayment(int? id)
        {
            if (!PermissionHelper.HasPermission("Receipts_Add")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            return RedirectToAction("Create", "Receipts", new { voucherId = id, area = "Admin" });
        }

        public ActionResult PrintVoucher(int? id)
        {
            bool isStampEnabled = db.SystemSettings.FirstOrDefault()?.IsStampEnabled ?? true;
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var voucher = db.PaymentVouchers.Include(v => v.GraduateApplication).Include(v => v.VoucherDetails.Select(d => d.FeeType)).Include(v => v.VoucherDetails.Select(d => d.BankAccount)).FirstOrDefault(v => v.Id == id);
            if (voucher == null) return HttpNotFound();
            ViewBag.ShowElectronicStamp = isStampEnabled;
            ViewBag.CurrencySymbol = "₪";
            ViewBag.AmountInWords = "فقط " + voucher.TotalAmount.ToString("N2") + " شيكل لا غير";
            return View(voucher);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Delete")) return RedirectToAction("AccessDenied", "AdminLogin");

            var voucher = db.PaymentVouchers.Find(id);
            if (voucher != null && voucher.Status != "مسدد")
            {
                var details = db.VoucherDetails.Where(d => d.PaymentVoucherId == id).ToList();
                db.VoucherDetails.RemoveRange(details);
                db.PaymentVouchers.Remove(voucher);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم حذف القسيمة بنجاح.";
            }
            return RedirectToAction("Index");
        }

        // ============================================================
        // شاشة البحث عن محامي /متدرب/خريج
        // ============================================================
        [HttpGet]
        public ActionResult SelectTrainee(string searchTerm, string userType = "Trainee")
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Add"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            var results = new List<GraduateApplication>();

            ViewBag.UserType = userType;
            ViewBag.SearchTerm = searchTerm;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var query = db.GraduateApplications.AsNoTracking()
                              .Include(a => a.ApplicationStatus);

                if (userType == "Lawyer")
                {
                    query = query.Where(a => a.ApplicationStatus.Name.Contains("مزاول"));
                }
                else if (userType == "Trainee")
                {
                    query = query.Where(a => a.ApplicationStatus.Name.Contains("متدرب") || a.ApplicationStatus.Name.Contains("خريج"));
                }

                results = query.Where(a => a.ArabicName.Contains(searchTerm) || a.NationalIdNumber.Contains(searchTerm))
                               .Take(20)
                               .ToList();
            }

            return View(results);
        }

        // ============================================================
        // إصدار قسيمة إيراد عام (شخص خارجي)
        // ============================================================
        [HttpGet]
        public ActionResult CreateGeneral()
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            var fees = db.FeeTypes.Include(f => f.BankAccount).Where(f => f.IsActive).ToList();

            var model = new CreateVoucherViewModel
            {
                CurrentTraineeStatus = "إيراد عام / شخص خارجي",
                ExpiryDate = DateTime.Now.AddDays(7),
                PaymentMethod = "نقدي",
                Fees = fees.Select(f => new FeeSelection
                {
                    FeeTypeId = f.Id,
                    FeeTypeName = f.Name,
                    Amount = f.DefaultAmount,
                    BankAccountId = f.BankAccountId,
                    BankName = f.BankAccount?.BankName,
                    IsSelected = false
                }).ToList()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateGeneral(CreateVoucherViewModel model)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Add")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (string.IsNullOrWhiteSpace(model.TraineeName))
            {
                ModelState.AddModelError("TraineeName", "يرجى إدخال اسم المستفيد/الدافع.");
            }

            if (ModelState.IsValid)
            {
                var selectedFees = model.Fees.Where(f => f.IsSelected).ToList();
                if (!selectedFees.Any()) { ModelState.AddModelError("", "يجب اختيار رسم واحد على الأقل."); return View(model); }

                var voucher = new PaymentVoucher
                {
                    CheckNumber = model.TraineeName,
                    IssueDate = DateTime.Now,
                    ExpiryDate = model.ExpiryDate,
                    Status = "صادر",
                    TotalAmount = selectedFees.Sum(f => f.Amount),
                    PaymentMethod = model.PaymentMethod,
                    IssuedByUserId = (int)Session["UserId"],
                    IssuedByUserName = Session["FullName"]?.ToString()
                };

                foreach (var fee in selectedFees)
                {
                    voucher.VoucherDetails.Add(new VoucherDetail { FeeTypeId = fee.FeeTypeId, Amount = fee.Amount, BankAccountId = fee.BankAccountId, Description = fee.FeeTypeName });
                }

                db.PaymentVouchers.Add(voucher);
                db.SaveChanges();
                return RedirectToAction("PrintVoucher", new { id = voucher.Id });
            }
            return View(model);
        }

        // ============================================================
        // إصدار قسيمة لطلب امتحان
        // ============================================================
        [HttpGet]
        public ActionResult CreateForExam(int? examAppId)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Add")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (examAppId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var app = db.ExamApplications.Find(examAppId);
            if (app == null) return HttpNotFound();

            var fees = db.FeeTypes.Include(f => f.BankAccount).Where(f => f.IsActive).ToList();
            var feeAmountSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "ExamFeeAmount");
            decimal examFeeAmount = feeAmountSetting != null ? Convert.ToDecimal(feeAmountSetting.SettingValue) : 50;

            var model = new CreateVoucherViewModel
            {
                TraineeName = app.FullName,
                CurrentTraineeStatus = "متقدم للامتحان (طلب رقم " + app.Id + ")",
                ExpiryDate = DateTime.Now.AddDays(7),
                PaymentMethod = "نقدي",
                Fees = fees.Select(f => new FeeSelection
                {
                    FeeTypeId = f.Id,
                    FeeTypeName = f.Name,
                    BankAccountId = f.BankAccountId,
                    BankName = f.BankAccount?.BankName,
                    IsSelected = f.Name.Contains("امتحان"),
                    Amount = f.Name.Contains("امتحان") ? examFeeAmount : f.DefaultAmount
                }).ToList()
            };

            return View("CreateGeneral", model);
        }

        // ============================================================
        // 4. تعديل قسيمة موجودة
        // ============================================================
        [HttpGet]
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var voucher = db.PaymentVouchers
                .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                .Include(v => v.VoucherDetails.Select(d => d.BankAccount))
                .FirstOrDefault(v => v.Id == id);

            if (voucher == null) return HttpNotFound();

            if (voucher.Status == "مسدد" || voucher.IsReceiptUploaded)
            {
                TempData["ErrorMessage"] = "عذراً، لا يمكن تعديل قسيمة تم سدادها أو تم رفع إيصال بنكي لها بالفعل.";
                return RedirectToAction("Index");
            }

            var allFees = db.FeeTypes.Include(f => f.BankAccount).Where(f => f.IsActive).ToList();

            var model = new CreateVoucherViewModel
            {
                TraineeName = voucher.CheckNumber,
                CurrentTraineeStatus = voucher.Status == "مسودة" ? "مسودة (مخفية عن المستفيد)" : "تعديل قسيمة رقم #" + voucher.Id.ToString("D5"),
                ExpiryDate = voucher.ExpiryDate,
                PaymentMethod = voucher.PaymentMethod,
                Fees = new List<FeeSelection>()
            };

            foreach (var detail in voucher.VoucherDetails)
            {
                model.Fees.Add(new FeeSelection
                {
                    FeeTypeId = detail.FeeTypeId,
                    FeeTypeName = detail.Description ?? detail.FeeType?.Name ?? "رسم مخصص",
                    Amount = detail.Amount,
                    BankAccountId = detail.BankAccountId,
                    BankName = detail.BankAccount?.BankName,
                    IsSelected = true
                });
            }

            var existingFeeIds = voucher.VoucherDetails.Select(d => d.FeeTypeId).ToList();
            var remainingFees = allFees.Where(f => !existingFeeIds.Contains(f.Id)).ToList();

            foreach (var f in remainingFees)
            {
                model.Fees.Add(new FeeSelection
                {
                    FeeTypeId = f.Id,
                    FeeTypeName = f.Name,
                    Amount = f.DefaultAmount,
                    BankAccountId = f.BankAccountId,
                    BankName = f.BankAccount?.BankName,
                    IsSelected = false
                });
            }

            ViewBag.VoucherId = voucher.Id;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int voucherId, CreateVoucherViewModel model)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            var voucher = db.PaymentVouchers.Include(v => v.VoucherDetails).FirstOrDefault(v => v.Id == voucherId);
            if (voucher == null) return HttpNotFound();

            if (voucher.Status == "مسدد" || voucher.IsReceiptUploaded)
            {
                TempData["ErrorMessage"] = "عذراً، لا يمكن تعديل قسيمة تم سدادها أو تم رفع إيصال بنكي لها بالفعل.";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                var selectedFees = model.Fees.Where(f => f.IsSelected).ToList();
                if (!selectedFees.Any())
                {
                    ModelState.AddModelError("", "يجب اختيار رسم واحد على الأقل.");
                    ViewBag.VoucherId = voucherId;
                    return View(model);
                }

                voucher.ExpiryDate = model.ExpiryDate;
                voucher.PaymentMethod = model.PaymentMethod;
                voucher.TotalAmount = selectedFees.Sum(f => f.Amount);

                voucher.Status = "بانتظار الدفع";

                db.VoucherDetails.RemoveRange(voucher.VoucherDetails);

                foreach (var fee in selectedFees)
                {
                    voucher.VoucherDetails.Add(new VoucherDetail
                    {
                        FeeTypeId = fee.FeeTypeId,
                        Amount = fee.Amount,
                        BankAccountId = fee.BankAccountId,
                        Description = fee.FeeTypeName
                    });
                }

                db.SaveChanges();
                TempData["SuccessMessage"] = $"تم تعديل واعتماد القسيمة رقم #{voucher.Id.ToString("D5")} بنجاح.";
                return RedirectToAction("PrintVoucher", new { id = voucher.Id });
            }

            ViewBag.VoucherId = voucherId;
            return View(model);
        }

        // ============================================================
        // الدالة المساعدة - يجب أن تكون داخل الكلاس
        // ============================================================
        private bool IsYearPaid(int traineeId, int year, string feeKeyword)
        {
            // 1. الفحص في جدول التجديدات الفعلي
            bool hasRenewalRecord = db.TraineeRenewals.Any(r => r.TraineeId == traineeId && r.RenewalYear == year);
            if (hasRenewalRecord) return true;

            // 2. الفحص في القسائم المسددة (لحماية إضافية في حال لم يرحل التجديد بعد)
            string targetYearStr = year.ToString();
            bool hasPaidVoucher = db.PaymentVouchers.Any(v =>
                v.GraduateApplicationId == traineeId &&
                v.Status == "مسدد" &&
                v.VoucherDetails.Any(d => d.Description.Contains(targetYearStr) && d.Description.Contains(feeKeyword.Replace("تجديد رسوم ", ""))));

            return hasPaidVoucher;
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}