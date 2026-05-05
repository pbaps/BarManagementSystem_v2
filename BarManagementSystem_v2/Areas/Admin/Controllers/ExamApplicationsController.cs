using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.IO;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ExamApplicationsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض القائمة
        public ActionResult Index(string status = "قيد المراجعة")
        {
            if (!PermissionHelper.HasPermission("ExamApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            var query = db.ExamApplications.Include(a => a.Gender).AsQueryable();

            if (status != "الكل")
            {
                query = query.Where(a => a.Status == status);
            }

            var applications = query.OrderByDescending(a => a.ApplicationDate).ToList();
            ViewBag.CurrentStatus = status;

            return View(applications);
        }


        // 2. التفاصيل
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("ExamApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var application = db.ExamApplications
                .Include(a => a.Qualifications)
                .Include(a => a.Gender)
                .FirstOrDefault(a => a.Id == id);

            if (application == null) return HttpNotFound();

            // 💡 جلب إعدادات النظام وتمريرها للواجهة
            var systemEnabledSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "IsExamSystemEnabled");
            ViewBag.IsExamSystemEnabled = systemEnabledSetting != null ? (systemEnabledSetting.SettingValue.ToLower() == "true") : true;

            var feeEnabledSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "IsExamFeeEnabled");
            ViewBag.IsFeeEnabled = feeEnabledSetting != null && feeEnabledSetting.SettingValue.ToLower() == "true";

            // 💡 التعديل الجديد: التحقق مما إذا كان الخريج قد استكمل بياناته وأنشأ ملف تدريب
            var gradApp = db.GraduateApplications.FirstOrDefault(g => g.ExamApplicationId == id);
            ViewBag.GradApp = gradApp; // تمرير ملف التدريب للواجهة

            return View(application);
        }

        // ==========================================
        // 💡 التعديل الجديد: دالة رفع نموذج التدريب (7 ورقات)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadSignedForm(int examId, int gradAppId, HttpPostedFileBase signedFormFile)
        {
            if (!PermissionHelper.HasPermission("ExamApplications_Decide"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            var gradApp = db.GraduateApplications.Find(gradAppId);
            var examApp = db.ExamApplications.Find(examId);

            if (gradApp != null && signedFormFile != null && signedFormFile.ContentLength > 0)
            {
                try
                {
                    string fileName = Path.GetFileName(signedFormFile.FileName);
                    string ext = Path.GetExtension(fileName);
                    string uniqueName = $"SignedForm_{gradApp.Id}_{Guid.NewGuid()}{ext}";
                    string dirPath = Server.MapPath("~/Uploads/TrainingForms");

                    if (!System.IO.Directory.Exists(dirPath))
                        System.IO.Directory.CreateDirectory(dirPath);

                    signedFormFile.SaveAs(Path.Combine(dirPath, uniqueName));

                    // حفظ مسار الملف في ملف الخريج
                    gradApp.SupervisorApprovalPath = $"/Uploads/TrainingForms/{uniqueName}";

                    // ترقية حالة ملف الخريج إلى قيد المراجعة أو بانتظار الاعتماد النهائي
                    var reviewStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "قيد المراجعة المبدئية" || s.Name == "بانتظار الاعتماد النهائي");
                    if (reviewStatus != null) gradApp.ApplicationStatusId = reviewStatus.Id;

                    // تحديث حالة طلب الامتحان لكي لا يبقى "بانتظار استكمال النواقص"
                    examApp.Status = "مستكمل (تم رفع النموذج)";

                    db.SaveChanges();
                    AuditService.LogAction("Upload Form", "ExamApplications", $"تم رفع نموذج التدريب للمتقدم: {examApp.FullName}");

                    TempData["SuccessMessage"] = "تم رفع النموذج الموقّع بنجاح. الملف الآن جاهز للاعتماد النهائي في قسم التدريب.";
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = "حدث خطأ أثناء الرفع: " + ex.Message;
                }
            }
            else
            {
                TempData["ErrorMessage"] = "الرجاء اختيار ملف صحيح للرفع.";
            }

            return RedirectToAction("Details", new { id = examId });
        }


        // ==========================================
        // 3. اعتماد طلب الانتساب (مدمجة: توليد مرور + رسوم)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApproveApplication(int id)
        {
            if (!PermissionHelper.HasPermission("ExamApplications_Decide"))
            {
                if (Request.IsAjaxRequest()) return Json(new { success = false, message = "ليس لديك صلاحية لإجراء هذه العملية." });
                return RedirectToAction("AccessDenied", "AdminLogin");
            }

            try
            {
                var application = db.ExamApplications.Find(id);
                if (application == null)
                {
                    if (Request.IsAjaxRequest()) return Json(new { success = false, message = "الطلب غير موجود." });
                    return HttpNotFound();
                }

                // أ. توليد كلمة مرور لتمكين الطالب من دخول بوابته
                string generatedPassword = "";
                if (!application.IsAccountCreated)
                {
                    generatedPassword = PasswordHelper.GenerateSecureRandomCode(6);
                    application.TemporaryPassword = PasswordHelper.HashPassword(generatedPassword);
                    application.IsAccountCreated = true;
                    TempData["GeneratedPassword"] = generatedPassword;
                }
                // ب. قراءة الإعدادات
                var systemEnabledSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "IsExamSystemEnabled");
                bool isExamSystemEnabled = systemEnabledSetting != null ? (systemEnabledSetting.SettingValue.ToLower() == "true") : true;
                // ب. قراءة إعداد الرسوم وتخطيها إذا كانت غير مفعلة
                var feeEnabledSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "IsExamFeeEnabled");
                bool isFeeEnabled = feeEnabledSetting != null && feeEnabledSetting.SettingValue.ToLower() == "true";
                string responseMessage = "";

                // 💡 السحر هنا: هل نظام الامتحان مُعطل بالكامل؟
                if (!isExamSystemEnabled)
                {
                    // 💡 ترقية مباشرة لخطوة ما بعد الامتحان (تجاوز الامتحان)
                    application.Status = "ناجح (بانتظار استكمال النواقص)";
                    responseMessage = "تم الاعتماد بنجاح. نظراً لإلغاء امتحان القبول في هذه الدورة، تم نقل المتقدم مباشرة لمرحلة استكمال النواقص (المشرف والمحكومية).";
                }
                // النظام مفعل، إذن نفحص الرسوم
                else if (isFeeEnabled)
                {
                    bool hasVoucher = db.PaymentVouchers.Any(v => v.CheckNumber == application.NationalIdNumber && v.Status != "ملغى");

                    if (!hasVoucher)
                    {
                        var feeAmountSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "ExamFeeAmount");
                        decimal feeAmount = feeAmountSetting != null ? Convert.ToDecimal(feeAmountSetting.SettingValue) : 50;

                        if (feeAmount <= 0)
                        {
                            application.Status = "مقبول للامتحان";
                            responseMessage = "تم الاعتماد بنجاح، قيمة الرسوم صفر، المتقدم مقبول للامتحان فوراً.";
                        }
                        else
                        {
                            var feeType = db.FeeTypes.FirstOrDefault(f => f.Name.Contains("امتحان") || f.Name.Contains("تسجيل"));

                            var voucher = new PaymentVoucher
                            {
                                IssueDate = DateTime.Now,
                                ExpiryDate = DateTime.Now.AddDays(14),
                                CheckNumber = application.NationalIdNumber,
                                TotalAmount = feeAmount,
                                Status = "بانتظار الدفع",
                                IssuedByUserName = User.Identity.Name ?? "System",
                                PaymentMethod = "إيداع بنكي",
                                VoucherDetails = new List<VoucherDetail>()
                            };

                            if (feeType != null)
                            {
                                voucher.VoucherDetails.Add(new VoucherDetail
                                {
                                    FeeTypeId = feeType.Id,
                                    BankAccountId = feeType.BankAccountId,
                                    Amount = feeAmount,
                                    Description = "رسوم التقدم لامتحان القبول - نقابة المحامين"
                                });
                            }
                            db.PaymentVouchers.Add(voucher);

                            application.Status = "بانتظار دفع الرسوم";
                            responseMessage = "تم الاعتماد وتم إصدار قسيمة دفع. المتقدم يحتاج لدفع الرسوم أولاً.";
                        }
                    }
                    else
                    {
                        application.Status = "بانتظار دفع الرسوم";
                        responseMessage = "المتقدم لديه قسيمة سابقة غير مسددة.";
                    }
                }
                else // النظام مفعل ولكن الرسوم غير مفعلة
                {
                    application.Status = "مقبول للامتحان";
                    responseMessage = "تم الاعتماد بنجاح، المتقدم مؤهل لدخول الامتحان مباشرة (الرسوم غير مفعلة).";
                }

                TempData["SuccessMessage"] = responseMessage;

                db.SaveChanges();
                AuditService.LogAction("قبول طلب", "ExamApplications", $"تم قبول المتقدم: {application.FullName}");

                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, message = responseMessage, password = generatedPassword });
                }

                return RedirectToAction("Details", new { id = application.Id });
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
            {
                var errorMessages = dbEx.EntityValidationErrors
                        .SelectMany(x => x.ValidationErrors)
                        .Select(x => $"الحقل ({x.PropertyName}): {x.ErrorMessage}");

                string fullError = string.Join("<br/>", errorMessages);

                if (Request.IsAjaxRequest()) return Json(new { success = false, message = "مشكلة في البيانات:<br/>" + fullError });
                TempData["ErrorMessage"] = fullError;
                return RedirectToAction("Details", new { id = id });
            }
            catch (Exception ex)
            {
                string exactError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                if (Request.IsAjaxRequest()) return Json(new { success = false, message = "خطأ سيرفر: " + exactError });
                TempData["ErrorMessage"] = "خطأ سيرفر: " + exactError;
                return RedirectToAction("Details", new { id = id });
            }
        }


        // 4. رفض الطلب
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reject(int id, string rejectionReason)
        {
            if (!PermissionHelper.HasPermission("ExamApplications_Decide"))
                return Json(new { success = false, message = "ليس لديك صلاحية لإجراء هذه العملية." });

            var application = db.ExamApplications.Find(id);
            if (application == null) return Json(new { success = false, message = "الطلب غير موجود." });

            application.Status = "مرفوض";
            application.RejectionReason = rejectionReason;
            application.IsAccountCreated = false;

            db.SaveChanges();
            AuditService.LogAction("رفض طلب", "ExamApplications", $"رفض: {application.FullName}");

            if (Request.IsAjaxRequest())
            {
                return Json(new { success = true, message = "تم رفض الطلب واعتماد السبب بنجاح." });
            }

            return RedirectToAction("Details", new { id = id });
        }

        // ==========================================
        // التراجع عن الرفض
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UndoRejection(int id)
        {
            if (!PermissionHelper.HasPermission("ExamApplications_Decide"))
                return Json(new { success = false, message = "ليس لديك صلاحية لإجراء هذه العملية." });

            var application = db.ExamApplications.Find(id);
            if (application == null) return Json(new { success = false, message = "الطلب غير موجود." });

            // إعادة الطلب لحالة المراجعة ومسح سبب الرفض
            application.Status = "قيد المراجعة";
            application.RejectionReason = null;

            db.SaveChanges();
            AuditService.LogAction("تراجع عن رفض", "ExamApplications", $"تم التراجع عن رفض المتقدم: {application.FullName}");

            if (Request.IsAjaxRequest())
            {
                return Json(new { success = true, message = "تم التراجع عن قرار الرفض وإعادة الطلب للمراجعة بنجاح." });
            }

            return RedirectToAction("Details", new { id = id });
        }

        // 5. استثناء
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Exempt(int id, string exceptionReason)
        {
            if (!PermissionHelper.HasPermission("ExamApplications_Exempt"))
                return Json(new { success = false, message = "ليس لديك صلاحية لإجراء هذه العملية." });

            var application = db.ExamApplications.Find(id);
            if (application == null) return Json(new { success = false, message = "الطلب غير موجود." });

            application.Status = "معفى من الامتحان";
            application.ExceptionReason = exceptionReason;
            application.IsAccountCreated = false;

            db.SaveChanges();
            AuditService.LogAction("استثناء", "ExamApplications", $"إعفاء: {application.FullName}");

            if (Request.IsAjaxRequest())
            {
                return Json(new { success = true, message = "تم اعتماد الاستثناء للمتقدم بنجاح." });
            }

            return RedirectToAction("Details", new { id = id });
        }

        // 6. إعادة توليد كلمة المرور
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RegeneratePassword(int id)
        {
            if (!PermissionHelper.HasPermission("ExamApplications_Decide"))
                return Json(new { success = false, message = "ليس لديك صلاحية لإجراء هذه العملية." });

            var application = db.ExamApplications.Find(id);
            if (application == null)
                return Json(new { success = false, message = "الطلب غير موجود." });

            string newPassword = PasswordHelper.GenerateSecureRandomCode(6);
            application.TemporaryPassword = PasswordHelper.HashPassword(newPassword);
            application.IsAccountCreated = true;

            db.SaveChanges();
            AuditService.LogAction("تحديث مرور", "ExamApplications", $"إعادة توليد كلمة مرور للمتقدم: {application.FullName}");

            return Json(new
            {
                success = true,
                message = "تم إنشاء كلمة مرور جديدة بنجاح.",
                password = newPassword
            });
        }


        // 7. تصدير بيانات الدخول
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ExportCredentials()
        {
            if (!PermissionHelper.HasPermission("ExamApplications_View")) return RedirectToAction("AccessDenied");

            var applications = db.ExamApplications.Where(a => a.Status == "مقبول للامتحان").ToList();

            if (!applications.Any())
            {
                TempData["ErrorMessage"] = "لا يوجد متقدمين مقبولين لتصدير بياناتهم.";
                return RedirectToAction("Index");
            }

            using (var package = new OfficeOpenXml.ExcelPackage())
            {
                var sheet = package.Workbook.Worksheets.Add("بيانات الدخول");
                sheet.View.RightToLeft = true;
                sheet.Cells[1, 1].Value = "الاسم";
                sheet.Cells[1, 2].Value = "رقم الهوية (اسم المستخدم)";
                sheet.Cells[1, 3].Value = "رقم الجوال";
                sheet.Cells[1, 4].Value = "كلمة المرور المؤقتة";
                sheet.Cells[1, 1, 1, 4].Style.Font.Bold = true;

                int row = 2;
                foreach (var app in applications)
                {
                    sheet.Cells[row, 1].Value = app.FullName;
                    sheet.Cells[row, 2].Value = app.NationalIdNumber;
                    sheet.Cells[row, 3].Value = app.MobileNumber;

                    if (!app.IsAccountCreated || string.IsNullOrEmpty(app.TemporaryPassword))
                    {
                        string newPassword = PasswordHelper.GenerateSecureRandomCode(6);
                        app.TemporaryPassword = PasswordHelper.HashPassword(newPassword);
                        app.IsAccountCreated = true;
                        sheet.Cells[row, 4].Value = newPassword;
                    }
                    else
                    {
                        sheet.Cells[row, 4].Value = "مفعل مسبقاً (مخفية للسرية)";
                    }

                    row++;
                }

                db.SaveChanges();
                sheet.Cells.AutoFitColumns();

                var stream = new System.IO.MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Student_Credentials.xlsx");
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}