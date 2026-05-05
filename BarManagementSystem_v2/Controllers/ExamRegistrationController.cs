using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Controllers
{
    [AllowAnonymous] // مسموح للجميع بدون تسجيل دخول
    public class ExamRegistrationController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // 1. عرض صفحة التسجيل
        // GET: عرض صفحة التسجيل
        [HttpGet]
        public ActionResult Create()
        {
            // =================================================================
            // 1. 🔒 التحقق من فترة التسجيل (بناءً على إعدادات النظام)
            // =================================================================
            // ✅ 1. التحقق من فترة التسجيل (تطبيق الملاحظة)
            var startDateSetting = db.SystemSettings.Find("ExamRegistrationStartDate");
            var endDateSetting = db.SystemSettings.Find("ExamRegistrationEndDate");

            if (startDateSetting != null && endDateSetting != null)
            {
                DateTime startDate, endDate;
                if (DateTime.TryParse(startDateSetting.SettingValue, out startDate) &&
                    DateTime.TryParse(endDateSetting.SettingValue, out endDate))
                {
                    var today = DateTime.Now.Date;
                    if (today < startDate || today > endDate)
                    {
                        ViewBag.StartDate = startDate;
                        ViewBag.EndDate = endDate;
                        return View("RegistrationClosed");
                    }
                }
            }
            // =================================================================

            // 2. تمرير معدلات القبول للفيو (للعلم فقط)
            var minHighSchool = db.SystemSettings.Find("MinHighSchoolScore");
            var minBachelor = db.SystemSettings.Find("MinBachelorScore");

            ViewBag.MinHighSchoolScore = minHighSchool?.SettingValue ?? "75";
            ViewBag.MinBachelorScore = minBachelor?.SettingValue ?? "65";

            var viewModel = new ExamApplicationViewModel
            {
                Genders = new SelectList(db.Genders, "Id", "Name")
            };
            return View(viewModel);
        }


        // 2. استقبال الطلب وحفظه
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ExamApplicationViewModel viewModel)
        {
            // 1. التحقق من فترة التسجيل (نفس المنطق الموجود في GET)
            var startDateSetting = db.SystemSettings.Find("ExamRegistrationStartDate");
            var endDateSetting = db.SystemSettings.Find("ExamRegistrationEndDate");

            if (startDateSetting != null && endDateSetting != null)
            {
                DateTime startDate, endDate;
                bool isStartValid = DateTime.TryParse(startDateSetting.SettingValue, out startDate);
                bool isEndValid = DateTime.TryParse(endDateSetting.SettingValue, out endDate);

                if (isStartValid && isEndValid)
                {
                    var today = DateTime.Now.Date;
                    if (today < startDate || today > endDate)
                    {
                        ViewBag.StartDate = startDate;
                        ViewBag.EndDate = endDate;
                        return View("RegistrationClosed");
                    }
                }
            }

            // 2. فحص مصيدة الروبوتات (Honeypot)
            string honeypot = Request.Form["WebsiteUrl_HP"];
            if (!string.IsNullOrEmpty(honeypot))
            {
                return RedirectToAction("Success");
            }

            // 3. التحقق من صحة رقم الهوية 
            if (!IsValidPalestinianID(viewModel.NationalIdNumber))
            {
                ModelState.AddModelError("NationalIdNumber", "رقم الهوية المدخل غير صحيح (يرجى التأكد من كتابة رقم هوية حقيقي).");
            }

            // 4. التحقق من التكرار
            if (db.ExamApplications.Any(a => a.NationalIdNumber == viewModel.NationalIdNumber))
            {
                ModelState.AddModelError("NationalIdNumber", "عذراً، هذا رقم الهوية مسجل لدينا مسبقاً.");
            }

            // =================================================================
            // 💡 التعديل الجديد: التحقق من الحد الأدنى للمعدلات من إعدادات النظام 💡
            // =================================================================
            var minHsSetting = db.SystemSettings.Find("MinHighSchoolScore");
            var minBaSetting = db.SystemSettings.Find("MinBachelorScore");

            double minHs = minHsSetting != null ? Convert.ToDouble(minHsSetting.SettingValue) : 75;
            double minBa = minBaSetting != null ? Convert.ToDouble(minBaSetting.SettingValue) : 65;

            if (viewModel.HighSchoolPercentage.HasValue && viewModel.HighSchoolPercentage.Value < minHs)
            {
                ModelState.AddModelError("HighSchoolPercentage", $"عذراً، معدل الثانوية العامة الخاص بك ({viewModel.HighSchoolPercentage.Value}%) أقل من الحد الأدنى للقبول وهو ({minHs}%).");
            }

            if (viewModel.BachelorPercentage.HasValue && viewModel.BachelorPercentage.Value < minBa)
            {
                ModelState.AddModelError("BachelorPercentage", $"عذراً، المعدل الجامعي الخاص بك ({viewModel.BachelorPercentage.Value}%) أقل من الحد الأدنى للقبول وهو ({minBa}%).");
            }
            // =================================================================

            if (ModelState.IsValid)
            {
                try
                {
                    // أ) تجهيز الكائن للحفظ
                    var application = new ExamApplication
                    {
                        FullName = viewModel.FullName,
                        NationalIdNumber = viewModel.NationalIdNumber,
                        BirthDate = viewModel.BirthDate,
                        GenderId = viewModel.GenderId,
                        MobileNumber = viewModel.MobileNumber,
                        WhatsAppNumber = viewModel.WhatsAppNumber,
                        TelegramChatId = viewModel.TelegramChatId,
                        Email = viewModel.Email,
                        ApplicationDate = DateTime.Now,
                        // 💡 حالة الطلب المبدئية تعتمد على إعدادات الامتحان
                        Status = "قيد المراجعة",

                        // الحساب غير مفعل عند التسجيل المبدئي
                        IsAccountCreated = false,

                        Qualifications = new List<ExamQualification>()
                    };

                    // نمرر رقم الهوية فقط لصفحة النجاح
                    TempData["NationalId"] = application.NationalIdNumber;

                    // ب) حفظ الملفات
                    application.HighSchoolCertificatePath = SaveFile(viewModel.HighSchoolCertificateFile, viewModel.NationalIdNumber, "HighSchool");
                    application.BachelorCertificatePath = SaveFile(viewModel.BachelorCertificateFile, viewModel.NationalIdNumber, "Bachelor");
                    application.PersonalIdPath = SaveFile(viewModel.PersonalIdFile, viewModel.NationalIdNumber, "ID");

                    // ج) إضافة المؤهلات
                    application.Qualifications.Add(new ExamQualification
                    {
                        QualificationType = "الثانوية العامة",
                        GraduationYear = viewModel.HighSchoolYear.Value,
                        GradePercentage = viewModel.HighSchoolPercentage.Value
                    });

                    application.Qualifications.Add(new ExamQualification
                    {
                        QualificationType = "البكالوريوس",
                        UniversityName = viewModel.UniversityName,
                        GraduationYear = viewModel.BachelorYear.Value,
                        GradePercentage = viewModel.BachelorPercentage.Value
                    });

                    // د) الحفظ في قاعدة البيانات
                    db.ExamApplications.Add(application);
                    db.SaveChanges();

                    return RedirectToAction("Success");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "حدث خطأ أثناء حفظ الطلب، يرجى المحاولة لاحقاً: " + ex.Message);
                }
            }

            // في حال وجود خطأ، نعيد تعبئة القوائم
            viewModel.Genders = new SelectList(db.Genders, "Id", "Name", viewModel.GenderId);

            // 💡 جلب حالة الإعدادات من قاعدة البيانات وتمريرها لواجهة النجاح
            var systemEnabledSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "IsExamSystemEnabled");
            ViewBag.IsExamSystemEnabled = systemEnabledSetting != null ? (systemEnabledSetting.SettingValue.ToLower() == "true") : true;

            // جلب حالة إعداد الرسوم من قاعدة البيانات
            var feeEnabledSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "IsExamFeeEnabled");
            ViewBag.IsFeeEnabled = feeEnabledSetting != null && feeEnabledSetting.SettingValue.ToLower() == "true";
            return View(viewModel);
        }

        // 3. صفحة النجاح
        // 3. صفحة النجاح
        public ActionResult Success()
        {
            var systemEnabledSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "IsExamSystemEnabled");
            ViewBag.IsExamSystemEnabled = systemEnabledSetting != null ? (systemEnabledSetting.SettingValue.ToLower() == "true") : true;

            var feeEnabledSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "IsExamFeeEnabled");
            ViewBag.IsFeeEnabled = feeEnabledSetting != null && feeEnabledSetting.SettingValue.ToLower() == "true";

            return View();
        }

        // دالة مساعدة لحفظ الملفات
        private string SaveFile(HttpPostedFileBase file, string nationalId, string typeSuffix)
        {
            if (file == null || file.ContentLength == 0) return null;

            // اسم الملف: رقم الهوية_نوع الملف_رقم عشوائي.الامتداد
            string ext = Path.GetExtension(file.FileName);
            string fileName = $"{nationalId}_{typeSuffix}_{Guid.NewGuid()}{ext}";

            // المسار: /Uploads/ExamApplicants/رقم_الهوية/
            string directoryPath = Server.MapPath($"~/Uploads/ExamApplicants/{nationalId}");

            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            string path = Path.Combine(directoryPath, fileName);
            file.SaveAs(path);

            return $"/Uploads/ExamApplicants/{nationalId}/{fileName}";
        }

 


        // =========================================================
        // خوارزمية فحص صحة رقم الهوية الفلسطينية الرسمية (Modulus 10)
        // =========================================================
        private bool IsValidPalestinianID(string id)
        {
            // يجب أن يكون 9 أرقام ولا يحتوي على نصوص
            if (string.IsNullOrWhiteSpace(id) || id.Length != 9 || !id.All(char.IsDigit))
                return false;

            int sum = 0;
            for (int i = 0; i < 9; i++)
            {
                int digit = int.Parse(id[i].ToString());
                if (i % 2 == 0) // الأماكن الزوجية (0, 2, 4) تضرب في 1
                {
                    sum += digit;
                }
                else // الأماكن الفردية (1, 3, 5) تضرب في 2
                {
                    int doubled = digit * 2;
                    sum += (doubled > 9) ? (doubled - 9) : doubled; // إذا كان الناتج أكبر من 9 نطرح 9
                }
            }
            return sum % 10 == 0; // يجب أن يكون المجموع من مضاعفات الـ 10
        }
    }
}