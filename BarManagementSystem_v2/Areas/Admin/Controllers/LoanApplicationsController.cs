using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class LoanApplicationsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private int GetCurrentUserId()
        {
            if (Session["UserId"] == null) return -1;
            return (int)Session["UserId"];
        }

        // ==========================================
        // 1. عرض الطلبات
        // ==========================================
        public ActionResult Index(string searchString)
        {
            if (!PermissionHelper.HasPermission("Loans_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var query = db.LoanApplications
                .Include(l => l.Lawyer)
                .Include(l => l.LoanType)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(l => l.Lawyer.ArabicName.Contains(searchString) || l.Lawyer.MembershipId == searchString);
            }
            return View(query.OrderByDescending(l => l.ApplicationDate).ToList());
        }

        // ==========================================
        // 2. التفاصيل
        // ==========================================
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("Loans_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var loan = db.LoanApplications
                .Include(l => l.Lawyer)
                .Include(l => l.LoanType)
                .Include(l => l.Guarantors.Select(g => g.LawyerGuarantor))
                .Include(l => l.Installments)
                .FirstOrDefault(l => l.Id == id);

            if (loan == null) return HttpNotFound();
            return View(loan);
        }

 
        // ==========================================
        // 3. إنشاء طلب قرض
        // ==========================================
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            // 1. القائمة العامة (للمقترض) - كل المحامين المزاولين
            var activeLawyers = db.GraduateApplications
                .Where(g => g.ApplicationStatus.Name == "محامي مزاول")
                .Select(g => new { Id = g.NationalIdNumber, Name = g.ArabicName + " - (" + g.MembershipId + ")" })
                .ToList();
            ViewBag.ActiveLawyersList = new SelectList(activeLawyers, "Id", "Name");

            // 2. 💡 السحر هنا: القائمة المفلترة (للكفلاء) 💡
            var eligibleGuarantorsQuery = db.GraduateApplications.Where(g => g.ApplicationStatus.Name == "محامي مزاول");

            // التحقق مما إذا كان المستخدم مديراً عاماً (تجاوز الفلترة)
            bool isGeneralManager = PermissionHelper.HasPermission("System_Admin");

            if (!isGeneralManager)
            {
                // استخراج معرفات من اقترضوا سابقاً
                var borrowerIds = db.LoanApplications.Select(l => l.LawyerId);
                // استخراج معرفات من كفلوا سابقاً
                var guarantorIds = db.Guarantors.Where(g => g.GuarantorType == "Lawyer" && g.LawyerGuarantorId != null).Select(g => g.LawyerGuarantorId.Value);

                // استبعادهم من القائمة
                eligibleGuarantorsQuery = eligibleGuarantorsQuery.Where(g => !borrowerIds.Contains(g.Id) && !guarantorIds.Contains(g.Id));
            }

            var eligibleGuarantors = eligibleGuarantorsQuery
                .Select(g => new { Id = g.NationalIdNumber, Name = g.ArabicName + " - (" + g.MembershipId + ")" })
                .ToList();

            ViewBag.EligibleGuarantorsList = new SelectList(eligibleGuarantors, "Id", "Name");

            var viewModel = new LoanApplicationViewModel
            {
                ApplicationDate = DateTime.Now,
                StartDate = DateTime.Now.AddMonths(1),
                LoanTypesList = new SelectList(db.LoanTypes.Where(t => t.IsActive), "Id", "Name")
            };
            return View(viewModel);
        }

        // ==========================================
        // 3. إنشاء طلب قرض (POST) - مع التحقق من سقف القرض
        // ==========================================
        // ==========================================
        // 3. إنشاء طلب قرض (POST) - مع التحقق من سقف القرض
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(LoanApplicationViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        var lawyer = db.GraduateApplications.FirstOrDefault(g => g.NationalIdNumber == viewModel.LawyerIdentifier);
                        if (lawyer == null)
                        {
                            TempData["SweetError"] = "لم يتم العثور على المحامي المحدد.";
                            return RedirectToAction("Create");
                        }

                        // 1. التحقق من سقف القرض وعدد الأقساط
                        var selectedLoanType = db.LoanTypes.Find(viewModel.LoanTypeId);
                        if (selectedLoanType != null)
                        {
                            if (viewModel.Amount > selectedLoanType.MaxAmount)
                            {
                                TempData["SweetError"] = $"مبلغ القرض ({viewModel.Amount} ₪) يتجاوز الحد الأقصى المسموح به لهذا النوع وهو ({selectedLoanType.MaxAmount} ₪).";
                                throw new Exception("Validation Failed");
                            }

                            if (viewModel.InstallmentCount > selectedLoanType.MaxInstallments)
                            {
                                TempData["SweetError"] = $"عدد الأقساط المدخل ({viewModel.InstallmentCount}) يتجاوز الحد الأقصى المسموح به وهو ({selectedLoanType.MaxInstallments} أشهر).";
                                throw new Exception("Validation Failed");
                            }
                        }

                        // 2. إنشاء رأس طلب القرض
                        var loanApp = new LoanApplication
                        {
                            LawyerId = lawyer.Id,
                            LoanTypeId = viewModel.LoanTypeId,
                            Amount = viewModel.Amount,
                            InstallmentCount = viewModel.InstallmentCount,
                            ApplicationDate = viewModel.ApplicationDate,
                            StartDate = viewModel.StartDate,
                            LoanReason = viewModel.LoanReason,
                            Governorate = viewModel.Governorate,
                            Notes = viewModel.Notes,
                            Status = "جديد",
                            IsDisbursed = false
                        };

                        db.LoanApplications.Add(loanApp);
                        db.SaveChanges();

                        // 3. إضافة الكفلاء مع التفاصيل الجديدة
                        if (viewModel.Guarantors != null && viewModel.Guarantors.Any())
                        {
                            foreach (var gModel in viewModel.Guarantors)
                            {
                                var guarantor = new Guarantor
                                {
                                    LoanApplicationId = loanApp.Id,
                                    GuarantorType = gModel.GuarantorType,
                                    IsOverride = gModel.IsOverride,

                                    ExternalName = gModel.ExternalName,
                                    ExternalIdNumber = gModel.ExternalIdNumber,
                                    BirthDate = gModel.BirthDate,
                                    MobileNumber = gModel.MobileNumber,
                                    HomeAddress = gModel.HomeAddress,
                                    JobTitle = gModel.JobTitle,
                                    Workplace = gModel.Workplace,
                                    WorkplaceEmployeeId = gModel.WorkplaceEmployeeId,
                                    EmploymentDate = gModel.EmploymentDate,
                                    BasicSalary = gModel.BasicSalary,
                                    NetSalary = gModel.NetSalary,
                                    BankName = gModel.BankName,
                                    BankAccountNumber = gModel.BankAccountNumber
                                };

                                if (gModel.GuarantorType == "Lawyer")
                                {
                                    var lawyerGuarantor = db.GraduateApplications.FirstOrDefault(gl => gl.NationalIdNumber == gModel.LawyerIdentifier);
                                    if (lawyerGuarantor != null) guarantor.LawyerGuarantorId = lawyerGuarantor.Id;
                                }
                                db.Guarantors.Add(guarantor);
                            }
                            db.SaveChanges();
                        }

                        transaction.Commit();
                        AuditService.LogAction("إنشاء طلب قرض", "LoanApplications", $"تم إنشاء قرض #{loanApp.Id} للمحامي {lawyer.ArabicName}");

                        TempData["SweetSuccess"] = "تم إنشاء طلب القرض بنجاح. يمكنك الآن طباعة النماذج وإرفاقها.";
                        return RedirectToAction("Details", new { id = loanApp.Id });
                    }
                    catch (Exception ex)
                    {
                        if (transaction != null && transaction.UnderlyingTransaction.Connection != null)
                            transaction.Rollback();

                        if (ex.Message != "Validation Failed")
                            TempData["SweetError"] = "حدث خطأ أثناء الحفظ: " + ex.Message;
                    }
                }
            }

            var activeLawyers = db.GraduateApplications.Where(g => g.ApplicationStatus.Name == "محامي مزاول").Select(g => new { Id = g.NationalIdNumber, Name = g.ArabicName + " - (" + g.MembershipId + ")" }).ToList();
            ViewBag.ActiveLawyersList = new SelectList(activeLawyers, "Id", "Name", viewModel.LawyerIdentifier);

            var eligibleGuarantorsQuery = db.GraduateApplications.Where(g => g.ApplicationStatus.Name == "محامي مزاول");
            if (!PermissionHelper.HasPermission("System_Admin"))
            {
                var borrowerIds = db.LoanApplications.Select(l => l.LawyerId);
                var guarantorIds = db.Guarantors.Where(g => g.GuarantorType == "Lawyer" && g.LawyerGuarantorId != null).Select(g => g.LawyerGuarantorId.Value);
                eligibleGuarantorsQuery = eligibleGuarantorsQuery.Where(g => !borrowerIds.Contains(g.Id) && !guarantorIds.Contains(g.Id));
            }
            ViewBag.EligibleGuarantorsList = new SelectList(eligibleGuarantorsQuery.Select(g => new { Id = g.NationalIdNumber, Name = g.ArabicName + " - (" + g.MembershipId + ")" }).ToList(), "Id", "Name");

            viewModel.LoanTypesList = new SelectList(db.LoanTypes.Where(t => t.IsActive), "Id", "Name", viewModel.LoanTypeId);
            return View(viewModel);
        }



        // ==========================================
        // 3.1 تعديل طلب قرض (Edit)
        // ==========================================
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var loan = db.LoanApplications
                .Include(l => l.Lawyer)
                .Include(l => l.Guarantors.Select(g => g.LawyerGuarantor))
                .FirstOrDefault(l => l.Id == id);

            if (loan == null) return HttpNotFound();

            if (loan.IsDisbursed || loan.Installments.Any())
            {
                TempData["SweetError"] = "لا يمكن تعديل بيانات القرض بعد جدولته أو صرفه.";
                return RedirectToAction("Details", new { id = id });
            }

            var activeLawyers = db.GraduateApplications.Where(g => g.ApplicationStatus.Name == "محامي مزاول").Select(g => new { Id = g.NationalIdNumber, Name = g.ArabicName + " - (" + g.MembershipId + ")" }).ToList();
            ViewBag.ActiveLawyersList = new SelectList(activeLawyers, "Id", "Name", loan.Lawyer.NationalIdNumber);

            var viewModel = new LoanApplicationViewModel
            {
                Id = loan.Id,
                LawyerIdentifier = loan.Lawyer.NationalIdNumber,
                LoanTypeId = loan.LoanTypeId,
                Amount = loan.Amount,
                InstallmentCount = loan.InstallmentCount,
                ApplicationDate = loan.ApplicationDate,
                StartDate = loan.StartDate,
                Notes = loan.Notes,
                LoanTypesList = new SelectList(db.LoanTypes.Where(t => t.IsActive), "Id", "Name", loan.LoanTypeId),

                Guarantors = loan.Guarantors.Select(g => new GuarantorViewModel
                {
                    GuarantorType = g.GuarantorType,
                    LawyerIdentifier = g.LawyerGuarantor?.NationalIdNumber,
                    IsOverride = g.IsOverride,
                    ExternalName = g.ExternalName,
                    ExternalIdNumber = g.ExternalIdNumber,
                    JobTitle = g.JobTitle,
                    Workplace = g.Workplace,
                    WorkplaceEmployeeId = g.WorkplaceEmployeeId,
                    NetSalary = g.NetSalary,
                    BankName = g.BankName,
                    BankAccountNumber = g.BankAccountNumber
                }).ToList()
            };

            return View(viewModel);
        }

        // ==========================================
        // 3.1 تعديل طلب قرض (POST) - مع التحقق
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(LoanApplicationViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        var loan = db.LoanApplications.Include(l => l.Guarantors).FirstOrDefault(l => l.Id == viewModel.Id);
                        if (loan == null) return HttpNotFound();
                        if (loan.IsDisbursed || loan.Installments.Any()) throw new Exception("لا يمكن التعديل بعد الجدولة.");

                        var selectedLoanType = db.LoanTypes.Find(viewModel.LoanTypeId);
                        if (selectedLoanType != null)
                        {
                            if (viewModel.Amount > selectedLoanType.MaxAmount)
                            {
                                TempData["SweetError"] = $"مبلغ القرض ({viewModel.Amount} ₪) يتجاوز الحد الأقصى المسموح به لهذا النوع وهو ({selectedLoanType.MaxAmount} ₪).";
                                throw new Exception("Validation Failed");
                            }

                            if (viewModel.InstallmentCount > selectedLoanType.MaxInstallments)
                            {
                                TempData["SweetError"] = $"عدد الأقساط المدخل ({viewModel.InstallmentCount}) يتجاوز الحد الأقصى المسموح به وهو ({selectedLoanType.MaxInstallments} أشهر).";
                                throw new Exception("Validation Failed");
                            }
                        }

                        var lawyer = db.GraduateApplications.FirstOrDefault(g => g.NationalIdNumber == viewModel.LawyerIdentifier);
                        if (lawyer != null) loan.LawyerId = lawyer.Id;

                        loan.LoanTypeId = viewModel.LoanTypeId;
                        loan.Amount = viewModel.Amount;
                        loan.InstallmentCount = viewModel.InstallmentCount;
                        loan.ApplicationDate = viewModel.ApplicationDate;
                        loan.StartDate = viewModel.StartDate;
                        loan.Notes = viewModel.Notes;
                        loan.LoanReason = viewModel.LoanReason;
                        loan.Governorate = viewModel.Governorate;

                        db.Guarantors.RemoveRange(loan.Guarantors); // حذف القديم

                        if (viewModel.Guarantors != null && viewModel.Guarantors.Any())
                        {
                            foreach (var gModel in viewModel.Guarantors)
                            {
                                var guarantor = new Guarantor
                                {
                                    LoanApplicationId = loan.Id,
                                    GuarantorType = gModel.GuarantorType,
                                    IsOverride = gModel.IsOverride,

                                    ExternalName = gModel.ExternalName,
                                    ExternalIdNumber = gModel.ExternalIdNumber,
                                    BirthDate = gModel.BirthDate,
                                    MobileNumber = gModel.MobileNumber,
                                    HomeAddress = gModel.HomeAddress,
                                    JobTitle = gModel.JobTitle,
                                    Workplace = gModel.Workplace,
                                    WorkplaceEmployeeId = gModel.WorkplaceEmployeeId,
                                    EmploymentDate = gModel.EmploymentDate,
                                    BasicSalary = gModel.BasicSalary,
                                    NetSalary = gModel.NetSalary,
                                    BankName = gModel.BankName,
                                    BankAccountNumber = gModel.BankAccountNumber
                                };

                                if (gModel.GuarantorType == "Lawyer")
                                {
                                    var lawyerGuarantor = db.GraduateApplications.FirstOrDefault(gl => gl.NationalIdNumber == gModel.LawyerIdentifier);
                                    if (lawyerGuarantor != null) guarantor.LawyerGuarantorId = lawyerGuarantor.Id;
                                }
                                db.Guarantors.Add(guarantor);
                            }
                        }

                        db.Entry(loan).State = EntityState.Modified;
                        db.SaveChanges();
                        transaction.Commit();

                        AuditService.LogAction("تعديل طلب قرض", "LoanApplications", $"تم تعديل قرض #{loan.Id}");
                        TempData["SweetSuccess"] = "تم تعديل الطلب بنجاح.";
                        return RedirectToAction("Details", new { id = loan.Id });
                    }
                    catch (Exception ex)
                    {
                        if (transaction != null && transaction.UnderlyingTransaction.Connection != null)
                            transaction.Rollback();

                        if (ex.Message != "Validation Failed")
                            TempData["SweetError"] = "خطأ أثناء التعديل: " + ex.Message;
                    }
                }
            }

            // ... (نفس كود إعادة تعبئة القوائم الموجود في دالة Create)
            var activeLawyers2 = db.GraduateApplications.Where(g => g.ApplicationStatus.Name == "محامي مزاول").Select(g => new { Id = g.NationalIdNumber, Name = g.ArabicName + " - (" + g.MembershipId + ")" }).ToList();
            ViewBag.ActiveLawyersList = new SelectList(activeLawyers2, "Id", "Name", viewModel.LawyerIdentifier);
            // ... (باقي كود الإرجاع)
            return View(viewModel);
        }

        // ==========================================
        // 4. توليد الأقساط (Generate Installments)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GenerateInstallments(int id)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var loan = db.LoanApplications.Include(l => l.Lawyer).Include(l => l.Installments).FirstOrDefault(l => l.Id == id);
            if (loan == null) return HttpNotFound();

            if (loan.Installments != null && loan.Installments.Any())
            {
                TempData["SweetError"] = "الأقساط مولدة بالفعل.";
                return RedirectToAction("Details", new { id = id });
            }

            var loanFeeType = db.FeeTypes.FirstOrDefault(f => f.Name.Contains("قرض") || f.Name.Contains("سداد"));
            if (loanFeeType == null) loanFeeType = db.FeeTypes.FirstOrDefault(); // Fallback

            int currentUserId = GetCurrentUserId();
            string currentUserName = Session["FullName"] as string ?? "System";
            decimal monthlyAmount = loan.Amount / loan.InstallmentCount;
            DateTime dueDate = loan.StartDate;

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    for (int i = 1; i <= loan.InstallmentCount; i++)
                    {
                        // 1. قسيمة (Voucher)
                        var voucher = new PaymentVoucher
                        {
                            GraduateApplicationId = loan.LawyerId,
                            IssueDate = DateTime.Now,
                            ExpiryDate = dueDate,
                            Status = "غير مدفوع",
                            TotalAmount = monthlyAmount,
                            PaymentMethod = "إيداع بنكي",
                            IssuedByUserId = currentUserId,
                            IssuedByUserName = currentUserName,
                            VoucherDetails = new List<VoucherDetail>()
                        };

                        voucher.VoucherDetails.Add(new VoucherDetail
                        {
                            FeeTypeId = loanFeeType?.Id ?? 1,
                            Amount = monthlyAmount,
                            Description = $"قسط قرض رقم {i} من {loan.InstallmentCount} - {loan.Lawyer.ArabicName}",
                            BankAccountId = loanFeeType?.BankAccountId ?? 1
                        });

                        db.PaymentVouchers.Add(voucher);
                        db.SaveChanges();

                        // 2. القسط (Installment)
                        var installment = new LoanInstallment
                        {
                            LoanApplicationId = loan.Id,
                            InstallmentNumber = i,
                            DueDate = dueDate,
                            Amount = monthlyAmount,
                            IsPaid = false,
                            Status = "غير مدفوع",
                            PaymentVoucherId = voucher.Id
                        };
                        db.LoanInstallments.Add(installment);

                        dueDate = dueDate.AddMonths(1);
                    }

                    loan.Status = "بانتظار الصرف";
                    db.Entry(loan).State = EntityState.Modified;
                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SweetSuccess"] = "تم جدولة الأقساط وإصدار قسائم السداد بنجاح.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["SweetError"] = "حدث خطأ أثناء الجدولة: " + ex.Message;
                }
            }
            return RedirectToAction("Details", new { id = id });
        }


        // ==========================================
        // 5. صرف القرض (Disburse) - هنا يتدخل المحاسب
        // ==========================================
        // ==========================================
        // 5. صرف القرض (Disburse) - هنا يتدخل المحاسب
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DisburseLoan(int id)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var loanApp = db.LoanApplications.Include(l => l.LoanType).Include(l => l.Lawyer).FirstOrDefault(l => l.Id == id);
                    if (loanApp == null) return HttpNotFound();

                    if (loanApp.IsDisbursed)
                    {
                        TempData["SweetError"] = "هذا القرض تم صرفه مسبقاً.";
                        return RedirectToAction("Details", new { id = id });
                    }

                    // 1. تحديث الحالة
                    loanApp.IsDisbursed = true;
                    loanApp.DisbursementDate = DateTime.Now;
                    loanApp.Status = "مفعل (تم الصرف)";
                    db.Entry(loanApp).State = EntityState.Modified;
                    db.SaveChanges(); // حفظ مؤقت داخل الترانزاكشن

                    // 2. القيد المحاسبي المزدوج للصرف
                    bool entryCreated = false;

                    // تمرير نفس الـ db context للخدمة المحاسبية بدلاً من فتح اتصال جديد قد يتعارض
                    using (var accService = new AccountingService(db))
                    {
                        entryCreated = accService.GenerateEntryForLoanDisbursement(loanApp.Id, GetCurrentUserId());
                    }

                    if (!entryCreated) throw new Exception("تم الإيقاف: فشل توليد القيد المحاسبي. راجع إعدادات حساب البنك وحساب ذمم القروض في الدليل المالي.");

                    // 💡 السحر المحاسبي: تسجيل القرض كدين أساسي في صندوق المحامي 💡
                    db.AdvocateLedgers.Add(new AdvocateLedger
                    {
                        AdvocateId = loanApp.LawyerId,
                        TransactionDate = loanApp.DisbursementDate ?? DateTime.Now,
                        TransactionType = "صرف قرض نقابي",
                        Debit = loanApp.Amount, // (عليه / دين) قيمة القرض بالكامل
                        Credit = 0,
                        Description = $"صرف مبلغ قرض من نوع ({loanApp.LoanType?.Name})",
                        ReferenceNumber = loanApp.Id.ToString(),
                        CreatedBy = Session["FullName"]?.ToString() ?? "System"
                    });

                    db.SaveChanges(); // حفظ المديونية في الصندوق

                    transaction.Commit();
                    AuditService.LogAction("صرف قرض", "LoanApplications", $"تم صرف مبلغ {loanApp.Amount} للمحامي {loanApp.Lawyer.ArabicName}");

                    TempData["SweetSuccess"] = "تم صرف القرض، وإنشاء القيد المحاسبي، وإضافة المديونية لصندوق المحامي بنجاح.";
                }
                catch (Exception ex)
                {
                    // فحص الترانزاكشن قبل الـ Rollback لمنع خطأ الـ Null Connection
                    if (transaction != null && transaction.UnderlyingTransaction.Connection != null)
                    {
                        transaction.Rollback();
                    }

                    string errorMessage = ex.Message;
                    if (ex.InnerException != null) errorMessage += " -> " + ex.InnerException.Message;

                    TempData["SweetError"] = "حدث خطأ يمنع الصرف: " + errorMessage;
                }
            }
            return RedirectToAction("Details", new { id = id });
        }

        // ==========================================
        // 6. رفع المرفقات والأوراق (Uploads)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadLoanDocument(int id, string docType, HttpPostedFileBase file)
        {
            if (!PermissionHelper.HasPermission("Loans_Manage") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var loan = db.LoanApplications.Find(id);
            if (loan == null) return HttpNotFound();

            if (file != null && file.ContentLength > 0)
            {
                try
                {
                    string folder = Server.MapPath($"~/Uploads/Loans/{loan.LawyerId}/");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                    string path = Path.Combine(folder, fileName);
                    file.SaveAs(path);
                    string dbPath = $"/Uploads/Loans/{loan.LawyerId}/{fileName}";

                    if (docType == "ApplicationForm") loan.ApplicationFormPath = dbPath;
                    else if (docType == "CouncilApproval") loan.CouncilApprovalPath = dbPath;
                    else if (docType == "MainPromissoryNote") loan.MainPromissoryNotePath = dbPath;
                    else if (docType == "DebtBond") loan.DebtBondPath = dbPath;
                    else if (docType.StartsWith("Guarantor_"))
                    {
                        int gId = int.Parse(docType.Split('_')[1]);
                        var guarantor = db.Guarantors.Find(gId);
                        if (guarantor != null) guarantor.GuarantorFormScannedPath = dbPath;
                    }

                    db.SaveChanges();
                    TempData["SweetSuccess"] = "تم رفع وحفظ المستند بنجاح.";
                }
                catch (Exception ex)
                {
                    TempData["SweetError"] = "فشل في رفع الملف: " + ex.Message;
                }
            }
            return RedirectToAction("Details", new { id = id });
        }

        // ==========================================
        // طباعة حزمة نماذج القرض (Print Documents)
        // ==========================================
        // ==========================================
        // طباعة حزمة نماذج القرض (Print Documents)
        // ==========================================
        [HttpGet]
        public ActionResult PrintDocuments(int? id)
        {
            if (!PermissionHelper.HasPermission("Loans_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var loan = db.LoanApplications
                .Include(l => l.Lawyer)
                .Include(l => l.Lawyer.ContactInfo)
                .Include(l => l.LoanType)
                .Include(l => l.Guarantors.Select(g => g.LawyerGuarantor))
                .Include(l => l.Guarantors.Select(g => g.LawyerGuarantor.ContactInfo))
                .Include(l => l.Installments)
                .FirstOrDefault(l => l.Id == id);

            if (loan == null) return HttpNotFound();

            // 💡 جلب أعضاء المجلس الفعالين فقط، وترتيبهم حسب حقل (DisplayOrder)
            ViewBag.BoardMembers = db.BoardMembers
                                     .Where(b => b.IsActive)
                                     .OrderBy(b => b.DisplayOrder)
                                     .ToList();

            return View(loan);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}