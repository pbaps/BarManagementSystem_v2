using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ContractTransactionsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        private const string STATUS_PENDING_PAYMENT = "بانتظار الدفع";
        private const string STATUS_PENDING_CERTIFICATION = "بانتظار التصديق";
        private const string STATUS_COMPLETED = "مكتمل";
        private const string STATUS_EXEMPT = "معفى (مكتمل)";

        private int GetCurrentUserId()
        {
            if (Session["UserId"] == null) return -1;
            return (int)Session["UserId"];
        }

        // ============================================================
        // 1. عرض سجل المعاملات والتصديقات
        // ============================================================
        [HttpGet]
        public ActionResult Index(string searchString)
        {
            if (!PermissionHelper.HasPermission("Contracts_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var query = db.ContractTransactions.AsNoTracking()
                .Include(c => c.Lawyer)
                .Include(c => c.ContractType)
                .Include(c => c.Employee)
                .AsQueryable();

            if (!String.IsNullOrEmpty(searchString))
            {
                query = query.Where(c => c.Id.ToString() == searchString ||
                                         c.Lawyer.ArabicName.Contains(searchString) ||
                                         c.Lawyer.MembershipId == searchString || // 💡 تم التعديل للبحث برقم العضوية
                                         c.ContractType.Name.Contains(searchString));
            }

            ViewBag.CurrentFilter = searchString;
            return View(query.OrderByDescending(c => c.TransactionDate).ToList());
        }

        // ============================================================
        // 2. إصدار معاملة تصديق جديدة (GET)
        // ============================================================
        [HttpGet]
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Contracts_Add") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var viewModel = new ContractTransactionViewModel();
            LoadDropdowns(viewModel);
            return View(viewModel);
        }

        // ============================================================
        // 3. حفظ المعاملة وإصدار قسيمة الدفع آلياً (POST)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ContractTransactionViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Contracts_Add") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var employeeId = GetCurrentUserId();
            var employeeName = Session["FullName"] as string;
            if (employeeId == -1) return RedirectToAction("Login", "AdminLogin", new { area = "Admin" });

            GraduateApplication lawyer = FindLawyer(viewModel.LawyerIdentifier);
            if (lawyer == null) ModelState.AddModelError("LawyerIdentifier", "لم يتم العثور على محامي بهذا المعرف.");
            else if (lawyer.ApplicationStatus?.Name != "محامي مزاول") ModelState.AddModelError("LawyerIdentifier", "لا يمكن تصديق المعاملة لأن المحامي غير مزاول.");

            if (viewModel.Parties == null || !viewModel.Parties.Any())
                ModelState.AddModelError("Parties", "يجب إضافة طرف واحد على الأقل للعقد.");

            var contractType = db.ContractTypes.Find(viewModel.ContractTypeId);

            if (!ModelState.IsValid)
            {
                LoadDropdowns(viewModel);
                return View(viewModel);
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    decimal lawyerShare = 0;
                    decimal barShare = 0;

                    if (contractType != null)
                    {
                        if (contractType.IsPercentageSplit)
                        {
                            decimal relativeAmount = contractType.HasRelativeFee ? (viewModel.ContractValue * (contractType.RelativeFeePercentage ?? 0)) : 0;
                            lawyerShare = relativeAmount * (contractType.LawyerPercentage ?? 0);
                            barShare = contractType.BaseFee + (relativeAmount * (contractType.BarPercentage ?? 0));
                        }
                        else
                        {
                            lawyerShare = contractType.LawyerAmount ?? 0;
                            barShare = contractType.BarAmount ?? 0;
                        }
                    }

                    var newTransaction = new ContractTransaction
                    {
                        TransactionDate = viewModel.TransactionDate,
                        LawyerId = lawyer.Id,
                        ContractTypeId = viewModel.ContractTypeId,
                        FinalFee = viewModel.FinalFee,
                        DeclaredValue = viewModel.ContractValue,
                        IsExempt = viewModel.IsExempt,
                        ExemptionReasonId = viewModel.IsExempt ? viewModel.ExemptionReasonId : null,
                        Notes = viewModel.Notes,
                        EmployeeId = employeeId,
                        Status = viewModel.IsExempt ? STATUS_EXEMPT : STATUS_PENDING_PAYMENT,
                        IsActingForSelf = viewModel.IsActingForSelf,
                        AgentLegalCapacity = viewModel.AgentLegalCapacity,
                        LawyerShareAmount = lawyerShare,
                        BarShareAmount = barShare
                    };

                    if (viewModel.IsExempt)
                    {
                        newTransaction.CertificationDate = DateTime.Now;
                        newTransaction.LawyerShareAmount = 0;
                        newTransaction.BarShareAmount = 0;
                    }
                    else
                    {
                        var defaultFeeType = db.FeeTypes.FirstOrDefault(f => f.Name.Contains("تصديق"));
                        var newVoucher = new PaymentVoucher
                        {
                            GraduateApplicationId = lawyer.Id,
                            TotalAmount = viewModel.FinalFee,
                            Status = "صادر",
                            IssueDate = DateTime.Now,
                            ExpiryDate = DateTime.Now.AddDays(7),
                            IssuedByUserId = employeeId,
                            IssuedByUserName = employeeName,
                            PaymentMethod = "نقدي"
                        };

                        var newDetail = new VoucherDetail
                        {
                            PaymentVoucher = newVoucher,
                            FeeTypeId = defaultFeeType?.Id ?? 1,
                            Amount = viewModel.FinalFee,
                            Description = $"رسوم تصديق: {contractType?.Name}",
                            BankAccountId = defaultFeeType?.BankAccountId ?? 1
                        };
                        db.VoucherDetails.Add(newDetail);
                        newTransaction.PaymentVoucher = newVoucher;
                    }

                    SavePartiesAndMinors(newTransaction, viewModel);
                    db.ContractTransactions.Add(newTransaction);

                    // 💡 يجب الحفظ هنا أولاً لتوليد ID المعاملة
                    db.SaveChanges();

                    // 💡 السحر: رمي المديونية في صندوق المحامي 💡
                    if (!viewModel.IsExempt)
                    {
                        db.AdvocateLedgers.Add(new AdvocateLedger
                        {
                            AdvocateId = lawyer.Id,
                            TransactionDate = DateTime.Now,
                            TransactionType = "رسوم تصديق عقد",
                            Debit = viewModel.FinalFee, // (عليه) الرسوم المستحقة
                            Credit = 0,
                            Description = $"رسوم تصديق نوع: {contractType?.Name}",
                            ReferenceNumber = newTransaction.Id.ToString(),
                            CreatedBy = employeeName
                        });
                        db.SaveChanges(); // حفظ حركة الصندوق
                    }

                    transaction.Commit();

                    if (viewModel.IsExempt)
                        TempData["SuccessMessage"] = "تم حفظ المعاملة المعفاة والتصديق عليها بنجاح.";
                    else
                    {
                        TempData["SuccessMessage"] = "تم إنشاء المعاملة وإصدار قسيمة الدفع بنجاح.";
                        TempData["AutoPrintVoucherId"] = newTransaction.PaymentVoucherId;
                    }

                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "خطأ أثناء الحفظ: " + ex.Message);
                    LoadDropdowns(viewModel);
                    return View(viewModel);
                }
            }
        }

        // ============================================================
        // 4. تعديل المعاملة (GET)
        // ============================================================
        [HttpGet]
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("Contracts_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var transaction = db.ContractTransactions
                .Include(t => t.Lawyer)
                .Include(t => t.Parties)
                .Include(t => t.Minors)
                .FirstOrDefault(t => t.Id == id);

            if (transaction == null) return HttpNotFound();

            if (transaction.Status == STATUS_COMPLETED || !string.IsNullOrEmpty(transaction.ScannedContractPath))
            {
                TempData["ErrorMessage"] = "لا يمكن تعديل معاملة مكتملة أو مؤرشفة.";
                return RedirectToAction("Index");
            }

            var viewModel = new ContractTransactionViewModel
            {
                Id = transaction.Id,
                TransactionDate = transaction.TransactionDate,
                // 💡 الاعتماد على MembershipId هنا!
                LawyerIdentifier = transaction.Lawyer.MembershipId ?? transaction.Lawyer.NationalIdNumber,
                ContractTypeId = transaction.ContractTypeId,
                ContractValue = transaction.DeclaredValue,
                FinalFee = transaction.FinalFee,
                IsExempt = transaction.IsExempt,
                ExemptionReasonId = transaction.ExemptionReasonId,
                Notes = transaction.Notes,
                IsActingForSelf = transaction.IsActingForSelf,
                AgentLegalCapacity = transaction.AgentLegalCapacity,

                Parties = transaction.Parties.Select(p => new TransactionPartyViewModel
                {
                    PartyType = p.PartyType,
                    PartyName = p.PartyName,
                    PartyIDNumber = p.PartyIDNumber,
                    ProvinceId = p.ProvinceId,
                    PartyRoleId = p.PartyRoleId
                }).ToList(),

                Minors = transaction.Minors.Select(m => new PassportMinorViewModel
                {
                    MinorName = m.MinorName,
                    MinorIDNumber = m.MinorIDNumber,
                    MinorRelationshipId = m.MinorRelationshipId
                }).ToList()
            };

            ViewBag.InitialLawyerName = transaction.Lawyer.ArabicName;

            LoadDropdowns(viewModel);
            return View(viewModel);
        }

        // ============================================================
        // 5. حفظ تعديل المعاملة (POST)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ContractTransactionViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Contracts_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var transactionToUpdate = db.ContractTransactions.Include(t => t.PaymentVoucher).FirstOrDefault(t => t.Id == viewModel.Id);
            if (transactionToUpdate == null) return HttpNotFound();

            GraduateApplication lawyer = FindLawyer(viewModel.LawyerIdentifier);
            if (lawyer == null) ModelState.AddModelError("LawyerIdentifier", "لم يتم العثور على محامي بهذا المعرف.");

            if (!ModelState.IsValid)
            {
                LoadDropdowns(viewModel);
                return View(viewModel);
            }

            using (var dbTransaction = db.Database.BeginTransaction())
            {
                try
                {
                    var contractType = db.ContractTypes.Find(viewModel.ContractTypeId);

                    decimal lawyerShare = 0; decimal barShare = 0;
                    if (contractType != null)
                    {
                        if (contractType.IsPercentageSplit)
                        {
                            decimal relativeAmount = contractType.HasRelativeFee ? (viewModel.ContractValue * (contractType.RelativeFeePercentage ?? 0)) : 0;
                            lawyerShare = relativeAmount * (contractType.LawyerPercentage ?? 0);
                            barShare = contractType.BaseFee + (relativeAmount * (contractType.BarPercentage ?? 0));
                        }
                        else
                        {
                            lawyerShare = contractType.LawyerAmount ?? 0;
                            barShare = contractType.BarAmount ?? 0;
                        }
                    }

                    transactionToUpdate.TransactionDate = viewModel.TransactionDate;
                    transactionToUpdate.LawyerId = lawyer.Id;
                    transactionToUpdate.ContractTypeId = viewModel.ContractTypeId;
                    transactionToUpdate.FinalFee = viewModel.FinalFee;
                    transactionToUpdate.DeclaredValue = viewModel.ContractValue;
                    transactionToUpdate.IsExempt = viewModel.IsExempt;
                    transactionToUpdate.ExemptionReasonId = viewModel.IsExempt ? viewModel.ExemptionReasonId : null;
                    transactionToUpdate.Notes = viewModel.Notes;
                    transactionToUpdate.IsActingForSelf = viewModel.IsActingForSelf;
                    transactionToUpdate.AgentLegalCapacity = viewModel.AgentLegalCapacity;
                    transactionToUpdate.LawyerShareAmount = viewModel.IsExempt ? 0 : lawyerShare;
                    transactionToUpdate.BarShareAmount = viewModel.IsExempt ? 0 : barShare;

                    if (transactionToUpdate.PaymentVoucher != null && transactionToUpdate.PaymentVoucher.Status == "صادر")
                    {
                        transactionToUpdate.PaymentVoucher.TotalAmount = viewModel.FinalFee;
                        var detail = db.VoucherDetails.FirstOrDefault(d => d.PaymentVoucherId == transactionToUpdate.PaymentVoucherId);
                        if (detail != null)
                        {
                            detail.Amount = viewModel.FinalFee;
                            detail.Description = $"رسوم تصديق: {contractType?.Name}";
                        }
                    }

                    var oldParties = db.TransactionParties.Where(p => p.ContractTransactionId == transactionToUpdate.Id);
                    db.TransactionParties.RemoveRange(oldParties);

                    var oldMinors = db.PassportMinors.Where(p => p.ContractTransactionId == transactionToUpdate.Id);
                    db.PassportMinors.RemoveRange(oldMinors);

                    db.SaveChanges();

                    SavePartiesAndMinors(transactionToUpdate, viewModel);

                    db.Entry(transactionToUpdate).State = EntityState.Modified;
                    db.SaveChanges();
                    dbTransaction.Commit();

                    TempData["SuccessMessage"] = "تم تعديل المعاملة بنجاح.";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    dbTransaction.Rollback();
                    ModelState.AddModelError("", "خطأ أثناء التعديل: " + ex.Message);
                    LoadDropdowns(viewModel);
                    return View(viewModel);
                }
            }
        }

        // ============================================================
        // 6. رفع العقد الممسوح ضوئياً
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UploadScan(int id, HttpPostedFileBase ScannedFile)
        {
            if (!PermissionHelper.HasPermission("Contracts_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return Json(new { success = false, message = "لا تملك صلاحية لرفع العقود." });

            var transaction = db.ContractTransactions.Find(id);
            if (transaction == null) return Json(new { success = false, message = "المعاملة غير موجودة." });

            if (ScannedFile == null || ScannedFile.ContentLength == 0)
                return Json(new { success = false, message = "الرجاء اختيار ملف." });

            try
            {
                string fileExtension = Path.GetExtension(ScannedFile.FileName);
                string fileName = $"Contract_{transaction.Id}_{Guid.NewGuid()}{fileExtension}";
                string path = Server.MapPath("~/Uploads/Contracts/");

                if (!Directory.Exists(path)) Directory.CreateDirectory(path);

                ScannedFile.SaveAs(Path.Combine(path, fileName));

                transaction.ScannedContractPath = $"/Uploads/Contracts/{fileName}";
                transaction.Status = STATUS_COMPLETED;
                if (!transaction.CertificationDate.HasValue) transaction.CertificationDate = DateTime.Now;

                db.Entry(transaction).State = EntityState.Modified;
                db.SaveChanges();

                return Json(new { success = true, redirectUrl = Url.Action("Index") });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطأ: " + ex.Message });
            }
        }

        // ============================================================
        // الدوال المساعدة (Helpers)
        // ============================================================

        private GraduateApplication FindLawyer(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier)) return null;
            return db.GraduateApplications.Include(g => g.ApplicationStatus)
                .FirstOrDefault(g =>
                    g.NationalIdNumber == identifier ||
                    g.MembershipId == identifier || // 💡 تم التعديل إلى MembershipId
                    g.ArabicName.Contains(identifier));
        }

        private void SavePartiesAndMinors(ContractTransaction transaction, ContractTransactionViewModel viewModel)
        {
            if (viewModel.Parties != null)
            {
                foreach (var p in viewModel.Parties)
                {
                    db.TransactionParties.Add(new TransactionParty
                    {
                        ContractTransaction = transaction,
                        PartyType = p.PartyType,
                        PartyName = p.PartyName,
                        PartyIDNumber = p.PartyIDNumber,
                        ProvinceId = p.ProvinceId,
                        PartyRoleId = p.PartyRoleId
                    });
                }
            }
            if (viewModel.Minors != null)
            {
                foreach (var m in viewModel.Minors.Where(x => !string.IsNullOrWhiteSpace(x.MinorName)))
                {
                    db.PassportMinors.Add(new PassportMinor
                    {
                        ContractTransaction = transaction,
                        MinorName = m.MinorName,
                        MinorIDNumber = m.MinorIDNumber,
                        MinorRelationshipId = m.MinorRelationshipId
                    });
                }
            }
        }

        [HttpPost]
        public JsonResult CheckLawyerStatus(string identifier)
        {
            var lawyer = FindLawyer(identifier);
            if (lawyer == null) return Json(new { success = false, message = "لم يتم العثور على محامٍ يطابق بيانات البحث." });

            bool isActive = false; string warningMessage = "";
            string statusName = lawyer.ApplicationStatus?.Name ?? "غير محدد";

            if (statusName == "محامي مزاول") { isActive = true; }
            else if (statusName == "محامي غير مزاول" || statusName == "بانتظار دفع الرسوم")
            {
                DateTime gracePeriodEnd = new DateTime(DateTime.Now.Year, 3, 31);
                var graceSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "RenewalGracePeriodEndDate");
                if (graceSetting != null && DateTime.TryParse(graceSetting.SettingValue, out DateTime parsedDate))
                    gracePeriodEnd = new DateTime(DateTime.Now.Year, parsedDate.Month, parsedDate.Day);

                if (DateTime.Now.Date <= gracePeriodEnd.Date)
                {
                    isActive = true;
                    warningMessage = "تحذير: المحامي لم يسدد رسوم التجديد، مسموح بالتصديق لوجوده ضمن فترة السماح.";
                }
                else { isActive = false; warningMessage = "انتهت فترة السماح الإدارية. لا يمكن التصديق."; }
            }
            else { isActive = false; warningMessage = $"مرفوض. حالة المحامي: {statusName}."; }

            return Json(new { success = true, name = lawyer.ArabicName, status = statusName, isActive = isActive, message = warningMessage });
        }

        [HttpGet]
        public JsonResult GetContractFee(int id)
        {
            var type = db.ContractTypes.Include(c => c.Currency).FirstOrDefault(c => c.Id == id);
            if (type == null) return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                success = true,
                baseFee = type.BaseFee,
                currency = type.Currency.Symbol,
                hasRelative = type.HasRelativeFee,
                percent = type.RelativeFeePercentage ?? 0
            }, JsonRequestBehavior.AllowGet);
        }

        private void LoadDropdowns(ContractTransactionViewModel model)
        {
            ViewBag.ContractTypeId = new SelectList(db.ContractTypes, "Id", "Name", model.ContractTypeId);
            ViewBag.ExemptionReasonId = new SelectList(db.ContractExemptionReasons, "Id", "Reason", model.ExemptionReasonId);
            ViewBag.ProvincesList = new SelectList(db.Provinces, "Id", "Name");
            ViewBag.PartyRolesList = new SelectList(db.PartyRoles, "Id", "Name");
            ViewBag.MinorRelationshipsList = new SelectList(db.MinorRelationships, "Id", "Name");
        }


        // ============================================================
        // 7. شاشة المحصل المالي (عرض العقود التي بانتظار الدفع)
        // ============================================================
        [HttpGet]
        public ActionResult PendingPayments()
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            // جلب المعاملات غير المسددة فقط
            var pendingContracts = db.ContractTransactions
                .Include(c => c.Lawyer)
                .Include(c => c.ContractType)
                .Include(c => c.PaymentVoucher)
                .Where(c => c.Status == "بانتظار الدفع" && c.PaymentVoucher != null && c.PaymentVoucher.Status == "صادر")
                .OrderBy(c => c.TransactionDate)
                .ToList();

            return View(pendingContracts);
        }

        // ============================================================
        // 8. اعتماد التحصيل المالي وإصدار سند قبض
        // ============================================================
        // ============================================================
        // 8. اعتماد التحصيل المالي وإصدار سند قبض وترحيل القيد
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmPayment(int transactionId)
        {
            if (!PermissionHelper.HasPermission("PaymentVouchers_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return Json(new { success = false, message = "لا تملك صلاحية التحصيل المالي." });

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var contractTx = db.ContractTransactions.Include(t => t.PaymentVoucher).FirstOrDefault(t => t.Id == transactionId);
                    if (contractTx == null || contractTx.PaymentVoucher == null) return HttpNotFound();

                    // 1. تحديث القسيمة
                    var voucher = contractTx.PaymentVoucher;
                    voucher.Status = "مسدد";

                    // 2. إصدار سند القبض (متوافق مع موديل Receipt)
                    var lastReceipt = db.Receipts.Where(r => r.Year == DateTime.Now.Year).OrderByDescending(r => r.SequenceNumber).FirstOrDefault();
                    int nextSeq = (lastReceipt != null) ? lastReceipt.SequenceNumber + 1 : 1;

                    var receipt = new Receipt
                    {
                        Id = voucher.Id,
                        SequenceNumber = nextSeq,
                        Year = DateTime.Now.Year,
                        BankPaymentDate = DateTime.Now,
                        IssuedByUserId = GetCurrentUserId(),
                        IssuedByUserName = Session["FullName"] as string ?? "مدير النظام",
                        CreationDate = DateTime.Now
                    };
                    db.Receipts.Add(receipt);

                    // 3. تحديث حالة العقد
                    contractTx.Status = "مكتمل";

                    // حفظ التغييرات الأساسية أولاً لتوليد الإيصال
                    db.SaveChanges();

                    // 4. 💡 السحر المحاسبي: ترحيل القيد الآلي 💡
                    using (var accService = new BarManagementSystem_v2.Services.AccountingService(db))
                    {
                        bool entryGenerated = accService.GenerateEntryForReceipt(receipt.Id);
                        if (!entryGenerated)
                            throw new Exception("فشل النظام في توليد القيد المحاسبي المزدوج.");
                    }

                    // 5. اعتماد المعاملة في قاعدة البيانات
                    transaction.Commit();

                    TempData["SweetSuccess"] = $"تم تحصيل ({voucher.TotalAmount}) وإصدار سند ({receipt.ReceiptNumber}) وترحيل القيد بنجاح.";

                    // توجيه الطابعة لطباعة السند
                    TempData["AutoPrintContractReceiptId"] = receipt.Id;

                    return RedirectToAction("PendingPayments");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["SweetError"] = "حدث خطأ أثناء التحصيل والترحيل: " + ex.Message;
                    return RedirectToAction("PendingPayments");
                }
            }
        }

        // ============================================================
        // 9. دوال الطباعة 
        // ============================================================
        private ContractPrintViewModel GetPrintViewModel(int keyId, bool isReceipt = false, bool isTransactionId = false)
        {
            ContractTransaction contractTx = null;
            PaymentVoucher voucher = null;
            Receipt receipt = null;

            if (isTransactionId)
            {
                contractTx = db.ContractTransactions
                    .Include(t => t.ContractType.Currency).Include(t => t.Lawyer).Include(t => t.Employee)
                    .Include(t => t.Parties.Select(p => p.Province)).Include(t => t.Parties.Select(p => p.PartyRole))
                    .Include(t => t.Minors.Select(m => m.MinorRelationship))
                    .FirstOrDefault(t => t.Id == keyId);

                if (contractTx != null && contractTx.PaymentVoucherId.HasValue)
                {
                    voucher = db.PaymentVouchers.Include(v => v.VoucherDetails.Select(d => d.FeeType)).FirstOrDefault(v => v.Id == contractTx.PaymentVoucherId);
                    if (voucher != null) receipt = db.Receipts.Find(voucher.Id); // 💡 لأن الـ Id مشترك
                }
            }
            else if (isReceipt)
            {
                receipt = db.Receipts.Find(keyId);
                if (receipt != null)
                {
                    // 💡 نستخدم receipt.Id لأنه هو نفسه PaymentVoucherId
                    voucher = db.PaymentVouchers.Include(v => v.VoucherDetails.Select(d => d.FeeType)).FirstOrDefault(v => v.Id == receipt.Id);
                    if (voucher != null) contractTx = db.ContractTransactions.Include(t => t.ContractType.Currency).Include(t => t.Lawyer).Include(t => t.Employee).FirstOrDefault(t => t.PaymentVoucherId == voucher.Id);
                }
            }
            else
            {
                voucher = db.PaymentVouchers.Include(v => v.VoucherDetails.Select(d => d.FeeType)).FirstOrDefault(v => v.Id == keyId);
                if (voucher != null)
                {
                    contractTx = db.ContractTransactions.Include(t => t.ContractType.Currency).Include(t => t.Lawyer).Include(t => t.Employee).FirstOrDefault(t => t.PaymentVoucherId == voucher.Id);
                    receipt = db.Receipts.Find(voucher.Id); // 💡 جلب الإيصال بناءً على تطابق المفتاح الأساسي
                }
            }

            if (contractTx == null) return null;

            string currencySymbol = contractTx.ContractType?.Currency?.Symbol ?? "₪";
            decimal amount = voucher?.TotalAmount ?? contractTx.FinalFee;

            return new ContractPrintViewModel
            {
                TransactionId = contractTx.Id,
                TransactionDate = contractTx.TransactionDate,
                LawyerName = contractTx.Lawyer.ArabicName,
                LawyerMembershipId = contractTx.Lawyer.MembershipId ?? contractTx.Lawyer.NationalIdNumber,
                ContractTypeName = contractTx.ContractType.Name,
                EmployeeName = contractTx.Employee?.FullName ?? "مدير النظام",
                VoucherId = voucher?.Id ?? 0,
                TotalAmount = amount,
                TotalAmountInWords = TafqeetHelper.ConvertToArabic(amount, currencySymbol),
                CurrencySymbol = currencySymbol,
                ReceiptFullNumber = receipt != null ? receipt.ReceiptNumber : "---", // 💡 استخدام الخاصية الموجودة في الموديل
                PaymentDate = receipt?.BankPaymentDate,
                BankReceiptNumber = receipt?.BankReceiptNumber,
                Parties = contractTx.Parties.ToList(),
                Minors = contractTx.Minors.ToList(),
                IsActingForSelf = contractTx.IsActingForSelf,
                AgentLegalCapacity = contractTx.AgentLegalCapacity,
                Details = voucher?.VoucherDetails.ToList() ?? new System.Collections.Generic.List<VoucherDetail>()
            };
        }

        public ActionResult PrintContractVoucher(int id)
        {
            var model = GetPrintViewModel(id, false, false);
            if (model == null) return HttpNotFound();
            return View("PrintContractVoucher", model);
        }

        public ActionResult PrintContractReceipt(int id)
        {
            var model = GetPrintViewModel(id, true, false);
            if (model == null) return HttpNotFound();
            return View("PrintContractReceipt", model);
        }

        public ActionResult PrintPassportAgency(int id)
        {
            var model = GetPrintViewModel(id, false, true);
            if (model == null) return HttpNotFound();
            return View("PrintPassportAgency", model);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}