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
    public class StampInventoryController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // ============================================================
        // 1. لوحة التحكم الرئيسية للطوابع (Dashboard)
        // ============================================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Stamps_Inventory") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            // 1. بيانات المتعهدين
            var contractors = db.StampContractors.Where(c => c.IsActive).ToList();

            // 2. بيانات الكتب (المخزون)
            var books = db.StampBooks.OrderByDescending(b => b.DateAdded).ToList();

            // 3. القسائم الجاهزة للصرف (مدفوعة ولم تصرف بعد)
            var usedVoucherIds = db.StampBookIssuances
                                   .Select(i => i.PaymentVoucherId)
                                   .Distinct();

            var pendingVouchers = db.PaymentVouchers
                .Include(v => v.Receipt)
                .Where(v => v.GraduateApplicationId == null &&
                            v.Receipt != null &&
                            !usedVoucherIds.Contains(v.Id))
                .OrderByDescending(v => v.IssueDate)
                .ToList();

            var viewModel = new StampDashboardViewModel
            {
                Contractors = contractors,
                AvailableBooks = books.Where(b => b.Status == "في المخزن").OrderBy(b => b.StartSerial).ToList(),
                IssuedBooks = books.Where(b => b.Status != "في المخزن").OrderByDescending(b => b.DateAdded).ToList(),
                PaidVouchersAwaitingIssuance = pendingVouchers
            };

            // تنبيه انخفاض المخزون
            if (viewModel.AvailableBooks.Count() <= 10)
            {
                TempData["SweetError"] = $"تنبيه: مخزون الدفاتر منخفض جداً (باقي {viewModel.AvailableBooks.Count()} دفتر فقط).";
            }

            return View(viewModel);
        }

        // ============================================================
        // 2. إدارة المتعهدين (Contractors)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateContractor(StampContractor model)
        {
            if (!PermissionHelper.HasPermission("Stamps_Inventory") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                model.IsActive = true;
                db.StampContractors.Add(model);
                db.SaveChanges();

                AuditService.LogAction("Add Contractor", "StampInventory", $"تم إضافة المتعهد: {model.Name}");
                TempData["SweetSuccess"] = "تم إضافة المتعهد بنجاح.";
            }
            else
            {
                TempData["SweetError"] = "بيانات المتعهد غير مكتملة أو خاطئة.";
            }
            return RedirectToAction("Index", new { tab = "contractors" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditContractor(StampContractor model)
        {
            if (!PermissionHelper.HasPermission("Stamps_Inventory") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (model.Id == 0 || string.IsNullOrEmpty(model.Name))
            {
                TempData["SweetError"] = "البيانات المرسلة غير مكتملة.";
                return RedirectToAction("Index", new { tab = "contractors" });
            }

            var contractor = db.StampContractors.Find(model.Id);
            if (contractor == null)
            {
                TempData["SweetError"] = "المتعهد غير موجود.";
                return RedirectToAction("Index", new { tab = "contractors" });
            }

            contractor.Name = model.Name;
            contractor.Phone = model.Phone;
            contractor.NationalId = model.NationalId;
            contractor.Governorate = model.Governorate;
            contractor.Location = model.Location;

            db.Entry(contractor).State = EntityState.Modified;
            db.SaveChanges();

            AuditService.LogAction("Edit Contractor", "StampInventory", $"تم تعديل المتعهد: {contractor.Name}");
            TempData["SweetSuccess"] = "تم تعديل بيانات المتعهد بنجاح.";

            return RedirectToAction("Index", new { tab = "contractors" });
        }


        // ============================================================
        // 3. إدارة المخزون (Create Stamp Books)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateStampBook(long StartSerial, int StampsPerBook, int NumberOfBooks, decimal ValuePerStamp, string CouncilDecisionRef)
        {
            if (!PermissionHelper.HasPermission("Stamps_Inventory") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (StampsPerBook <= 0 || ValuePerStamp <= 0 || StartSerial <= 0 || NumberOfBooks <= 0)
            {
                TempData["SweetError"] = "بيانات غير صحيحة (يجب أن تكون القيم أكبر من صفر).";
                return RedirectToAction("Index", new { tab = "inventory" });
            }

            long totalStamps = (long)StampsPerBook * NumberOfBooks;
            long finalEndSerial = StartSerial + totalStamps - 1;

            // التحقق من عدم تداخل الأرقام التسلسلية
            bool conflict = db.Stamps.Any(s => s.SerialNumber >= StartSerial && s.SerialNumber <= finalEndSerial);
            if (conflict)
            {
                TempData["SweetError"] = $"يوجد تعارض: الأرقام التسلسلية من {StartSerial} إلى {finalEndSerial} مستخدمة مسبقاً.";
                return RedirectToAction("Index", new { tab = "inventory" });
            }

            try
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    long currentStart = StartSerial;

                    for (int i = 0; i < NumberOfBooks; i++)
                    {
                        long currentEnd = currentStart + StampsPerBook - 1;

                        // 1. إنشاء الدفتر الرئيسي
                        var book = new StampBook
                        {
                            StartSerial = currentStart,
                            EndSerial = currentEnd,
                            Quantity = StampsPerBook,
                            ValuePerStamp = ValuePerStamp,
                            CouncilDecisionRef = CouncilDecisionRef,
                            DateAdded = DateTime.Now,
                            Status = "في المخزن"
                        };
                        db.StampBooks.Add(book);
                        db.SaveChanges(); // لحفظ الـ ID واستخدامه

                        // 2. إنشاء الطوابع الفردية داخل الدفتر
                        var stampsList = new List<Stamp>();
                        for (long s = currentStart; s <= currentEnd; s++)
                        {
                            stampsList.Add(new Stamp
                            {
                                StampBookId = book.Id,
                                SerialNumber = s,
                                Value = ValuePerStamp,
                                Status = "في المخزن" 
                               
                            });
                        }
                        db.Stamps.AddRange(stampsList);

                        currentStart = currentEnd + 1;
                    }

                    db.SaveChanges();
                    transaction.Commit();
                }

                AuditService.LogAction("Add Stamp Books", "StampInventory", $"تم توريد {NumberOfBooks} دفاتر (إجمالي {totalStamps} طابع). من {StartSerial} لـ {finalEndSerial}");
                TempData["SweetSuccess"] = $"تم إضافة {NumberOfBooks} دفتر بنجاح (بإجمالي {totalStamps} طابع).";
            }
            catch (Exception ex)
            {
                TempData["SweetError"] = "حدث خطأ أثناء حفظ الدفاتر: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab = "inventory" });
        }

        // ============================================================
        // 4. صرف الدفاتر مقابل قسيمة بنكية مدفوعة (Issuance)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult IssueBook(StampDashboardViewModel model)
        {
            if (!PermissionHelper.HasPermission("Stamps_Issue") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            int contractorId = model.SelectedContractorId;
            int bookId = model.SelectedBookId;

            if (!int.TryParse(model.VoucherId, out int voucherId))
            {
                TempData["SweetError"] = "رقم القسيمة غير صالح.";
                return RedirectToAction("Index");
            }

            var voucher = db.PaymentVouchers.Include(v => v.Receipt).FirstOrDefault(v => v.Id == voucherId);
            if (voucher == null || voucher.Receipt == null)
            {
                TempData["SweetError"] = "القسيمة غير موجودة أو لم يتم تسديدها في البنك بعد.";
                return RedirectToAction("Index");
            }

            var book = db.StampBooks.Find(bookId);
            if (book == null)
            {
                TempData["SweetError"] = "الدفتر المطلوب غير موجود.";
                return RedirectToAction("Index");
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. تسجيل عملية الصرف
                    var issuance = new StampBookIssuance
                    {
                        ContractorId = contractorId,
                        StampBookId = bookId,
                        PaymentVoucherId = voucherId,
                        IssuanceDate = DateTime.Now
                    };
                    db.StampBookIssuances.Add(issuance);

                    // 2. تحديث حالة الدفتر (الأب)
                    book.Status = "مع المتعهد";
                    db.Entry(book).State = EntityState.Modified;

                    // 3. تحديث سريع لجميع الطوابع الفردية داخل الدفتر باستخدام SQL مباشر (لضمان السرعة)
                    db.Database.ExecuteSqlCommand(
                        "UPDATE Stamps SET Status = N'مع المتعهد', ContractorId = {0} WHERE StampBookId = {1}",
                        contractorId, book.Id
                    );

                    db.SaveChanges();
                    transaction.Commit();

                    AuditService.LogAction("Issue Stamp Book", "StampInventory", $"تم صرف الدفتر {book.Id} للمتعهد {contractorId} بقسيمة {voucherId}");
                    TempData["SweetSuccess"] = $"تم صرف الدفتر بنجاح! الأرقام من ({book.StartSerial} - إلى - {book.EndSerial}) أصبحت بعهدة المتعهد.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["SweetError"] = "حدث خطأ أثناء الصرف: " + ex.Message;
                }
            }

            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}