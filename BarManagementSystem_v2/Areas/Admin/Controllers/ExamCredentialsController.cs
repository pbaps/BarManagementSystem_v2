using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
 
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks; // ضروري
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class ExamCredentialsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

 

        // Index كما هو ...
        public ActionResult Index(int? examId)
        {
            if (!PermissionHelper.HasPermission("ExamApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            ViewBag.Exams = new SelectList(db.Exams.Where(e => e.IsActive).OrderByDescending(e => e.StartTime), "Id", "Title", examId);

            var query = db.ExamEnrollments
                .Include(e => e.ExamApplication)
                .Include(e => e.GraduateApplication.User)
                .AsQueryable();

            if (examId.HasValue) query = query.Where(e => e.ExamId == examId);
            else query = query.Where(e => false);

            return View(query.ToList());
        }

        // =========================================================================
        // ✅ التعديل الجذري: تحويل الدالة إلى async Task لمنع تعليق الصفحة
        // =========================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> GenerateAndExport(int examId, bool sendNotifications = false)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied");

            var exam = await db.Exams.FindAsync(examId); // استخدام await
            if (exam == null) return HttpNotFound();

            var enrollments = await db.ExamEnrollments
                .Include(e => e.ExamApplication)
                .Include(e => e.GraduateApplication.User)
                .Where(e => e.ExamId == examId)
                .ToListAsync(); // استخدام ToListAsync

            if (!enrollments.Any())
            {
                AlertError("لا يوجد متقدمين.");
                return RedirectToAction("Index", new { examId });
            }

            // إعداد ملف الإكسل في الذاكرة
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("بيانات الدخول");
                worksheet.View.RightToLeft = true;

                string[] headers = { "م", "الاسم", "المستخدم", "كلمة المرور", "الموبايل", "حالة الإرسال" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[1, i + 1].Value = headers[i];
                    worksheet.Cells[1, i + 1].Style.Font.Bold = true;
                    worksheet.Cells[1, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    worksheet.Cells[1, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                int row = 2;
                foreach (var item in enrollments)
                {
                    string name = "", nid = "", email = "", mobile = "";
                    long? telegramId = null;

                    string plainPassword = new Random().Next(100000, 999999).ToString();
                    string hashedPassword = PasswordHelper.HashPassword(plainPassword);

                    if (item.ExamApplication != null)
                    {
                        name = item.ExamApplication.FullName;
                        nid = item.ExamApplication.NationalIdNumber;
                        email = item.ExamApplication.Email;
                        mobile = item.ExamApplication.MobileNumber;
                        telegramId = item.ExamApplication.TelegramChatId;

                        item.ExamApplication.TemporaryPassword = hashedPassword;
                        item.ExamApplication.IsAccountCreated = true;
                    }
                    else if (item.GraduateApplication != null)
                    {
                        name = item.GraduateApplication.ArabicName;
                        nid = item.GraduateApplication.NationalIdNumber;
                        email = item.GraduateApplication.User?.Email ?? "";
                        telegramId = item.GraduateApplication.TelegramChatId;

                        if (item.GraduateApplication.User != null)
                        {
                            item.GraduateApplication.User.HashedPassword = hashedPassword;
                            if (item.GraduateApplication.User.Username != nid)
                                item.GraduateApplication.User.Username = nid;
                        }
                    }

                    worksheet.Cells[row, 1].Value = row - 1;
                    worksheet.Cells[row, 2].Value = name;
                    worksheet.Cells[row, 3].Value = nid;
                    worksheet.Cells[row, 4].Value = plainPassword;
                    worksheet.Cells[row, 5].Value = mobile;
                    worksheet.Cells[row, 4].Style.Font.Color.SetColor(System.Drawing.Color.Red);

                    string sendStatus = "توليد فقط";

                    // ✅ الإرسال الفوري باستخدام await لمنع الـ Deadlock
                    if (sendNotifications)
                    {
                        try
                        {
                            bool emailSent = false, telegramSent = false;

                            if (!string.IsNullOrEmpty(email))
                            {
                                await EmailService.SendEmailAsync(email, "بيانات دخول الامتحان", GetEmailBody(name, nid, plainPassword));
                                emailSent = true;
                            }

                            if (telegramId.HasValue)
                            {
                                string msg = $"🔐 *بيانات الامتحان*\nالمستخدم: `{nid}`\nكلمة المرور: `{plainPassword}`\nرابط: http://pba.ps/ExamPortal";
                                await TelegramService.SendMessageAsync(telegramId.Value, msg);
                                telegramSent = true;
                            }

                            if (emailSent && telegramSent) sendStatus = "إيميل + تليجرام";
                            else if (emailSent) sendStatus = "إيميل فقط";
                            else if (telegramSent) sendStatus = "تليجرام فقط";
                            else sendStatus = "فشل (لا يوجد بيانات)";
                        }
                        catch (Exception ex)
                        {
                            sendStatus = "خطأ: " + ex.Message;
                        }
                    }

                    worksheet.Cells[row, 6].Value = sendStatus;
                    row++;
                }

                await db.SaveChangesAsync(); // ✅ حفظ غير متزامن
                worksheet.Cells.AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                string fileName = $"Credentials_{exam.Title}_{DateTime.Now:HHmm}.xlsx";
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }

        // =========================================================
        // 3. إرسال جماعي (Bulk Email)
        // =========================================================
        [HttpPost]
        public ActionResult SendBulkEmails(int examId)
        {
            // نستخدم Task.Run لفصل العملية عن واجهة المستخدم تماماً
            Task.Run(async () =>
            {
                try
                {
                    using (var bgDb = new ApplicationDbContext())
                    {
                        var enrollments = await bgDb.ExamEnrollments
                            .Include(e => e.ExamApplication)
                            .Include(e => e.GraduateApplication.User)
                            .Where(e => e.ExamId == examId)
                            .ToListAsync();

                        foreach (var item in enrollments)
                        {
                            try
                            {
                                string email = "", name = "", nid = "";
                                long? telegramId = null;
                                string plainPass = new Random().Next(100000, 999999).ToString();
                                string hashedPass = PasswordHelper.HashPassword(plainPass);

                                if (item.ExamApplication != null)
                                {
                                    email = item.ExamApplication.Email;
                                    name = item.ExamApplication.FullName;
                                    nid = item.ExamApplication.NationalIdNumber;
                                    telegramId = item.ExamApplication.TelegramChatId;
                                    item.ExamApplication.TemporaryPassword = hashedPass;
                                    item.ExamApplication.IsAccountCreated = true;
                                }
                                else if (item.GraduateApplication != null)
                                {
                                    email = item.GraduateApplication.User?.Email;
                                    name = item.GraduateApplication.ArabicName;
                                    nid = item.GraduateApplication.NationalIdNumber;
                                    telegramId = item.GraduateApplication.TelegramChatId;
                                    if (item.GraduateApplication.User != null)
                                        item.GraduateApplication.User.HashedPassword = hashedPass;
                                }

                                if (!string.IsNullOrEmpty(email))
                                    await EmailService.SendEmailAsync(email, "بيانات الامتحان", GetEmailBody(name, nid, plainPass));

                                if (telegramId.HasValue)
                                {
                                    string msg = $"🔐 *تحديث بيانات*\nمستخدم: `{nid}`\nباسورد: `{plainPass}`";
                                    await TelegramService.SendMessageAsync(telegramId.Value, msg);
                                }
                            }
                            catch (Exception innerEx)
                            {
                                // تسجيل الخطأ إن وجد في ملف لوج أو تجاهله للاستمرار
                                System.Diagnostics.Debug.WriteLine(innerEx.Message);
                            }
                        }
                        await bgDb.SaveChangesAsync();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Bulk Error: " + ex.Message);
                }
            });

            return Json(new { success = true, message = "تم بدء الإرسال في الخلفية. يمكنك إغلاق هذه الصفحة." });
        }

        // 4. إرسال فردي (مهم جداً لكشف الأخطاء)
        [HttpPost]
        public async Task<ActionResult> SendIndividualCredentials(int enrollmentId)
        {
            try
            {
                // ... (نفس كود الإرسال الفردي السابق) ...
                // تأكد أنك تستخدم await في كل استدعاء

                var item = await db.ExamEnrollments
                    .Include(e => e.ExamApplication)
                    .Include(e => e.GraduateApplication.User)
                    .FirstOrDefaultAsync(e => e.Id == enrollmentId);

                if (item == null) return Json(new { success = false, message = "غير موجود" });

                string email = "", name = "", nid = "";
                long? telegramId = null;
                string plainPass = new Random().Next(100000, 999999).ToString();
                string hashedPass = PasswordHelper.HashPassword(plainPass);

                if (item.ExamApplication != null)
                {
                    email = item.ExamApplication.Email;
                    name = item.ExamApplication.FullName;
                    nid = item.ExamApplication.NationalIdNumber;
                    telegramId = item.ExamApplication.TelegramChatId;
                    item.ExamApplication.TemporaryPassword = hashedPass;
                    item.ExamApplication.IsAccountCreated = true;
                }
                else if (item.GraduateApplication != null)
                {
                    email = item.GraduateApplication.User?.Email;
                    name = item.GraduateApplication.ArabicName;
                    nid = item.GraduateApplication.NationalIdNumber;
                    telegramId = item.GraduateApplication.TelegramChatId;
                    if (item.GraduateApplication.User != null)
                        item.GraduateApplication.User.HashedPassword = hashedPass;
                }

                await db.SaveChangesAsync();

                string log = "";
                if (!string.IsNullOrEmpty(email))
                {
                    await EmailService.SendEmailAsync(email, "بيانات الدخول", GetEmailBody(name, nid, plainPass));
                    log += "تم الإيميل. ";
                }
                else log += "لا يوجد إيميل. ";

                if (telegramId.HasValue)
                {
                    string msg = $"🔐 *بيانات دخول الامتحان*\n\nالاسم: {name}\nالمستخدم: `{nid}`\nكلمة المرور: `{plainPass}`\n\nرابط الدخول: http://pba.ps/ExamPortal";
                    await TelegramService.SendMessageAsync(telegramId.Value, msg);
                    log += "تم تليجرام.";
                }
                else log += "لا يوجد تليجرام.";

                return Json(new { success = true, message = $"تم: {log}" });
            }
            catch (Exception ex)
            {
                // هذا هو أهم جزء! سيعرض لك سبب الخطأ في رسالة منبثقة
                return Json(new { success = false, message = "خطأ فني: " + ex.Message });
            }
        }

        private string GetEmailBody(string name, string username, string password)
        {
            return $@"<div style='direction:rtl;text-align:right'><h3>مرحباً {name}</h3><p>المستخدم: {username}<br>كلمة المرور: {password}</p><a href='http://pba.ps/ExamPortal'>رابط الامتحان</a></div>";
        }
    }
}