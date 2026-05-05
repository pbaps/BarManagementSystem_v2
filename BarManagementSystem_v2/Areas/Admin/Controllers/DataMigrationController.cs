using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class DataMigrationController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("System_Admin")) return RedirectToAction("AccessDenied", "AdminLogin");
            return View();
        }

        // =================================================================
        // 1. تحميل نماذج الإكسل الفارغة (Templates)
        // =================================================================
        [HttpGet]
        public ActionResult DownloadLawyersTemplate()
        {
          //  ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage())
            {
                var sheet = package.Workbook.Worksheets.Add("بيانات المحامين الشاملة");
                sheet.View.RightToLeft = true;

                // 💡 الأعمدة الـ 21 التي طلبتها بالترتيب الدقيق 💡
                string[] headers = {
                    "رقم الهوية", "رقم العضوية", "اسم المحامي", "تاريخ الميلاد", "تاريخ المزاولة",
                    "رقم الحساب", "رقم الجوال", "اسم المكتب", "المحافظة", "العنوان",
                    "عنوان المكتب - المدينة", "عنوان المكتب - الشارع", "هاتف المكتب", "جوال المكتب",
                    "بداية التدريب", "نهاية التدريب", "ملاحظات", "الحالة المهنية", "الجنس",
                    "فرع البنك", "اسم المدرب"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    sheet.Cells[1, i + 1].Value = headers[i];
                    sheet.Cells[1, i + 1].Style.Font.Bold = true;
                    sheet.Cells[1, i + 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    sheet.Cells[1, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                }
                sheet.Cells.AutoFitColumns();

                byte[] fileBytes = package.GetAsByteArray();
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Lawyers_Comprehensive_Template.xlsx");
            }
        }

        [HttpGet]
        public ActionResult DownloadFeesTemplate()
        {
          ///  ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage())
            {
                var sheet = package.Workbook.Worksheets.Add("الرسوم التاريخية");
                sheet.View.RightToLeft = true;

                string[] headers = { "رقم الهوية للمحامي", "السنة المالية", "نوع الرسم (مثال: مزاولة)", "المبلغ المطلوب (شيكل)", "حالة الدفع (مسدد/غير مسدد/معفى)", "تاريخ السداد (yyyy-MM-dd)", "رقم الإيصال أو قرار الإعفاء" };
                for (int i = 0; i < headers.Length; i++)
                {
                    sheet.Cells[1, i + 1].Value = headers[i];
                    sheet.Cells[1, i + 1].Style.Font.Bold = true;
                    sheet.Cells[1, i + 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    sheet.Cells[1, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGreen);
                }
                sheet.Cells.AutoFitColumns();

                // 💡 التعديل هنا أيضاً
                byte[] fileBytes = package.GetAsByteArray();
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Fees_History_Template.xlsx");
            }
        }

        // =================================================================
        // 2. استيراد بيانات المحامين المزاولين
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ImportLawyers(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return Json(new { success = false, message = "الرجاء رفع ملف إكسل." });

            int addedCount = 0, updatedCount = 0;
      ///      ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    using (var package = new ExcelPackage(file.InputStream))
                    {
                        var sheet = package.Workbook.Worksheets.FirstOrDefault();
                        if (sheet == null) throw new Exception("الملف فارغ.");

                        // جلب الثوابت الأساسية
                        var defaultStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول");
                        if (defaultStatus == null) { defaultStatus = new ApplicationStatus { Name = "محامي مزاول" }; db.ApplicationStatuses.Add(defaultStatus); db.SaveChanges(); }

                        var advocateType = db.UserTypes.FirstOrDefault(t => t.NameEnglish == "Advocate" || t.NameArabic.Contains("مزاول"));
                        var idType = db.NationalIdTypes.FirstOrDefault(n => n.Name == "هوية");

                        var maleGender = db.Genders.FirstOrDefault(g => g.Name == "ذكر")?.Id ?? 1;
                        var femaleGender = db.Genders.FirstOrDefault(g => g.Name == "أنثى")?.Id ?? 2;

                        for (int row = 2; row <= sheet.Dimension.Rows; row++)
                        {
                            // قراءة كافة الأعمدة الـ 21 (استخدام .Text أفضل للتواريخ في EPPlus)
                            string nationalId = sheet.Cells[row, 1].Text?.Trim();
                            string membershipNo = sheet.Cells[row, 2].Text?.Trim();
                            string fullName = sheet.Cells[row, 3].Text?.Trim();
                            string birthDateStr = sheet.Cells[row, 4].Text?.Trim();
                            string practiceDateStr = sheet.Cells[row, 5].Text?.Trim();
                            string bankAccount = sheet.Cells[row, 6].Text?.Trim();
                            string mobile = sheet.Cells[row, 7].Text?.Trim();
                            string officeName = sheet.Cells[row, 8].Text?.Trim();
                            string gov = sheet.Cells[row, 9].Text?.Trim();
                            string address = sheet.Cells[row, 10].Text?.Trim();
                            string officeCity = sheet.Cells[row, 11].Text?.Trim();
                            string officeStreet = sheet.Cells[row, 12].Text?.Trim();
                            string officePhone = sheet.Cells[row, 13].Text?.Trim();
                            string officeMobile = sheet.Cells[row, 14].Text?.Trim();
                            string trainStartStr = sheet.Cells[row, 15].Text?.Trim();
                            string trainEndStr = sheet.Cells[row, 16].Text?.Trim();
                            string notes = sheet.Cells[row, 17].Text?.Trim();
                            string professionalStatus = sheet.Cells[row, 18].Text?.Trim();
                            string genderStr = sheet.Cells[row, 19].Text?.Trim();
                            string bankBranch = sheet.Cells[row, 20].Text?.Trim();
                            string supervisorName = sheet.Cells[row, 21].Text?.Trim();

                            if (string.IsNullOrEmpty(nationalId) || string.IsNullOrEmpty(fullName)) continue;

                            // 1. تحويل التواريخ
                            DateTime.TryParse(birthDateStr, out DateTime birthDate);
                            DateTime.TryParse(practiceDateStr, out DateTime practiceDate);
                            DateTime.TryParse(trainStartStr, out DateTime trainStartDate);
                            DateTime.TryParse(trainEndStr, out DateTime trainEndDate);

                            // 2. معالجة الجنس والحالة المهنية
                            int genderId = (genderStr == "أنثى" || genderStr == "انثى") ? femaleGender : maleGender;

                            var appStatus = defaultStatus;
                            if (!string.IsNullOrEmpty(professionalStatus))
                            {
                                appStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == professionalStatus);
                                if (appStatus == null)
                                {
                                    appStatus = new ApplicationStatus { Name = professionalStatus };
                                    db.ApplicationStatuses.Add(appStatus);
                                    db.SaveChanges();
                                }
                            }

                            // 3. البحث عن المدرب (إن وجد)
                            int? supervisorId = null;
                            if (!string.IsNullOrEmpty(supervisorName))
                            {
                                var sup = db.GraduateApplications.FirstOrDefault(s => s.ArabicName == supervisorName || s.ArabicName.Contains(supervisorName));
                                if (sup != null) supervisorId = sup.Id;
                            }

                            // 4. تجميع بيانات المكتب في الـ Notes (لحفظها بأمان إذا لم يكن لها حقول مستقلة في الداتابيز)
                            string comprehensiveNotes = notes;
                            if (!string.IsNullOrEmpty(officeName)) comprehensiveNotes += $"\nاسم المكتب: {officeName}";
                            if (!string.IsNullOrEmpty(officePhone)) comprehensiveNotes += $" | هاتف المكتب: {officePhone}";
                            if (!string.IsNullOrEmpty(officeMobile)) comprehensiveNotes += $" | جوال المكتب: {officeMobile}";
                            if (!string.IsNullOrEmpty(officeCity)) comprehensiveNotes += $"\nعنوان المكتب: {officeCity} - {officeStreet}";
                            if (supervisorId == null && !string.IsNullOrEmpty(supervisorName)) comprehensiveNotes += $"\nاسم المدرب المستورد: {supervisorName}";

                            // 5. إنشاء أو تحديث المستخدم (User)
                            var user = db.Users.FirstOrDefault(u => u.IdentificationNumber == nationalId);
                            if (user == null)
                            {
                                user = new User
                                {
                                    Username = nationalId,
                                    IdentificationNumber = nationalId,
                                    FullName = fullName,
                                    Email = $"{nationalId}@pba.ps",
                                    HashedPassword = PasswordHelper.HashPassword(nationalId),
                                    IsActive = true,
                                    UserTypeId = advocateType?.Id ?? 2,
                                    CreatedAt = DateTime.Now
                                };
                                db.Users.Add(user);
                                db.SaveChanges();
                            }

                            // 6. إنشاء أو تحديث ملف النقابة (GraduateApplication)
                            var lawyer = db.GraduateApplications.FirstOrDefault(g => g.NationalIdNumber == nationalId);
                            if (lawyer == null)
                            {
                                lawyer = new GraduateApplication
                                {
                                    UserId = user.Id,
                                    NationalIdNumber = nationalId,
                                    ArabicName = fullName,
                                    EnglishName = "",
                                    Nationality = "فلسطينية",
                                    BirthPlace = "غير محدد",
                                    BirthDate = birthDate > DateTime.MinValue ? birthDate : new DateTime(1980, 1, 1),
                                    TraineeSerialNo = membershipNo, // رقم العضوية
                                    PracticeStartDate = practiceDate > DateTime.MinValue ? practiceDate : (DateTime?)null,
                                    TrainingStartDate = trainStartDate > DateTime.MinValue ? trainStartDate : (DateTime?)null,
                                    SubmissionDate = DateTime.Now,
                                    ApplicationStatusId = appStatus.Id,
                                    NationalIdTypeId = idType.Id,
                                    GenderId = genderId,
                                    SupervisorId = supervisorId,
                                    AccountNumber = bankAccount,
                                    BankBranch = bankBranch,
                                    Notes = comprehensiveNotes,

                                    ContactInfo = new ContactInfo
                                    {
                                        Id = user.Id,
                                        MobileNumber = mobile ?? "",
                                        Governorate = gov ?? "غير محدد",
                                        City = "غير محدد",
                                        Street = address ?? "غير محدد",
                                        Email = $"{nationalId}@pba.ps"
                                    }
                                };
                                db.GraduateApplications.Add(lawyer);
                                addedCount++;
                            }
                            else
                            {
                                // تحديث بيانات قائمة
                                lawyer.TraineeSerialNo = membershipNo;
                                lawyer.PracticeStartDate = practiceDate > DateTime.MinValue ? practiceDate : lawyer.PracticeStartDate;
                                lawyer.TrainingStartDate = trainStartDate > DateTime.MinValue ? trainStartDate : lawyer.TrainingStartDate;
                                lawyer.ApplicationStatusId = appStatus.Id;
                                lawyer.AccountNumber = bankAccount ?? lawyer.AccountNumber;
                                lawyer.BankBranch = bankBranch ?? lawyer.BankBranch;
                                lawyer.SupervisorId = supervisorId ?? lawyer.SupervisorId;
                                lawyer.Notes = string.IsNullOrEmpty(lawyer.Notes) ? comprehensiveNotes : lawyer.Notes + "\n" + comprehensiveNotes;
                                updatedCount++;
                            }
                        }
                        db.SaveChanges();
                        transaction.Commit();
                        AuditService.LogAction("Data Migration", "System_Admin", $"تم استيراد/تحديث ملف بيانات المحامين. (إضافة: {addedCount}, تحديث: {updatedCount})"); return Json(new { success = true, message = $"تم استيراد الملف الشامل بنجاح!<br>إضافة: {addedCount} | تحديث: {updatedCount}." });
                    }
                }
                catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
                {
                    transaction.Rollback();
                    var errors = dbEx.EntityValidationErrors.SelectMany(x => x.ValidationErrors).Select(x => $"[{x.PropertyName}: {x.ErrorMessage}]");
                    return Json(new { success = false, message = "خطأ في التحقق من البيانات: " + string.Join(" | ", errors) });
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                {
                    transaction.Rollback();
                    var inner = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                    return Json(new { success = false, message = "خطأ في قاعدة البيانات: " + inner });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = "حدث خطأ غير متوقع: " + ex.Message });
                }
            }
        }

        // =================================================================
        // 3. استيراد الرسوم التاريخية السابقة
        // =================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ImportHistoricalFees(HttpPostedFileBase file)
        {
            if (file == null) return Json(new { success = false, message = "الرجاء رفع ملف." });

            int processedCount = 0;
        ///    ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    using (var package = new ExcelPackage(file.InputStream))
                    {
                        var sheet = package.Workbook.Worksheets.FirstOrDefault();
                        if (sheet == null) throw new Exception("الملف فارغ.");

                        // 💡 جلب الحساب البنكي الافتراضي مرة واحدة خارج اللوب لتسريع الأداء 💡
                        var defaultBank = db.BankAccounts.FirstOrDefault(b => b.IsActive) ?? db.BankAccounts.FirstOrDefault();
                        if (defaultBank == null) throw new Exception("لا يوجد حساب بنكي فعال في النظام! يرجى إضافته من الإعدادات المالية أولاً.");

                        var feeType = db.FeeTypes.FirstOrDefault(f => f.Name.Contains("مزاولة"));

                        if (feeType == null)
                        {
                            var defaultRev = db.Accounts.FirstOrDefault(a => a.Code.StartsWith("4")) ?? db.Accounts.FirstOrDefault();
                            feeType = new FeeType
                            {
                                Name = "رسوم مزاولة (مستوردة)",
                                DefaultAmount = 0,
                                IsActive = true,
                                BankAccountId = defaultBank.Id,
                                RevenueAccountId = defaultRev?.Id ?? 1
                            };
                            db.FeeTypes.Add(feeType);
                            db.SaveChanges();
                        }

                        for (int row = 2; row <= sheet.Dimension.Rows; row++)
                        {
                            string nationalId = sheet.Cells[row, 1].Value?.ToString()?.Trim();
                            string yearStr = sheet.Cells[row, 2].Value?.ToString()?.Trim();
                            string amountStr = sheet.Cells[row, 4].Value?.ToString()?.Trim();
                            string status = sheet.Cells[row, 5].Value?.ToString()?.Trim();
                            string paymentDateStr = sheet.Cells[row, 6].Value?.ToString()?.Trim();
                            string receiptRef = sheet.Cells[row, 7].Value?.ToString()?.Trim();

                            if (string.IsNullOrEmpty(nationalId)) continue;

                            var lawyer = db.GraduateApplications.FirstOrDefault(g => g.NationalIdNumber == nationalId);
                            if (lawyer == null) continue;

                            decimal.TryParse(amountStr, out decimal amount);
                            DateTime.TryParse(paymentDateStr, out DateTime paymentDate);

                            var voucher = new PaymentVoucher
                            {
                                GraduateApplicationId = lawyer.Id,
                                CheckNumber = lawyer.ArabicName,
                                TotalAmount = amount,
                                IssueDate = new DateTime(int.Parse(yearStr), 1, 1),
                                ExpiryDate = new DateTime(int.Parse(yearStr), 12, 31),
                                Status = status == "مسدد" || status == "معفى" ? status : "غير مسدد",
                                IssuedByUserName = "Data Migration",
                                PaymentMethod = "إيداع بنكي",
                                VoucherDetails = new List<VoucherDetail>()
                            };

                            // 💡 التعديل هنا: إضافة BankAccountId لتفاصيل القسيمة 💡
                            voucher.VoucherDetails.Add(new VoucherDetail
                            {
                                FeeTypeId = feeType.Id,
                                Amount = amount,
                                Description = $"رسوم مزاولة سنة {yearStr}",
                                BankAccountId = defaultBank.Id // تمرير الحساب البنكي لحل الخطأ
                            });

                            db.PaymentVouchers.Add(voucher);
                            db.SaveChanges();

                            if (status == "مسدد")
                            {
                                var receipt = new Receipt
                                {
                                    Id = voucher.Id,
                                    Year = paymentDate.Year > 2000 ? paymentDate.Year : int.Parse(yearStr),
                                    SequenceNumber = row,
                                    BankReceiptNumber = string.IsNullOrEmpty(receiptRef) ? "أرصدة افتتاحية" : receiptRef,
                                    BankPaymentDate = paymentDate > DateTime.MinValue ? paymentDate : new DateTime(int.Parse(yearStr), 1, 1),
                                    CreationDate = DateTime.Now,
                                    IssuedByUserName = "Data Migration"
                                };
                                db.Receipts.Add(receipt);
                            }

                            processedCount++;
                        }

                        db.SaveChanges();
                        transaction.Commit();
                        AuditService.LogAction("Data Migration", "System_Admin", $"تم استيراد ملف الرسوم التاريخية بنجاح ({processedCount} سجل).");
                        return Json(new { success = true, message = $"تم استيراد {processedCount} سجل مالي بنجاح." });
                    }
                }
                catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
                {
                    transaction.Rollback();
                    var errors = dbEx.EntityValidationErrors.SelectMany(x => x.ValidationErrors).Select(x => $"[{x.PropertyName}: {x.ErrorMessage}]");
                    return Json(new { success = false, message = "خطأ في التحقق من البيانات: " + string.Join(" | ", errors) });
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
                {
                    transaction.Rollback();
                    var inner = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                    return Json(new { success = false, message = "خطأ في قاعدة البيانات: " + inner });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = "حدث خطأ: " + (ex.InnerException?.InnerException?.Message ?? ex.Message) });
                }
            }
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}