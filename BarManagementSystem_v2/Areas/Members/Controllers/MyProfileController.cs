using BarManagementSystem_v2.Areas.Members.ViewModels;
using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Members.Controllers
{
    [Authorize]
    public class MyProfileController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==========================================
        // المرحلة الأولى: البيانات الأساسية والصورة
        // ==========================================
        [HttpGet]
        public ActionResult CompleteProfile()
        {
            int userId = Convert.ToInt32(Session["UserId"]);
            var application = db.GraduateApplications
                                .Include(a => a.ApplicationStatus)
                                .Include(a => a.ContactInfo)
                                .Include(a => a.Supervisor)
                                .FirstOrDefault(a => a.UserId == userId);

            if (application == null) return RedirectToAction("Login", "Account");

            // ⛔ تم حذف شرط المنع من هنا! الآن العضو المعتمد يمكنه الدخول وتعديل بياناته براحة ⛔
            // ⛔ وتم حذف الكود الخاطئ الذي يحاول قراءة الصورة من طلب الامتحان ⛔

            var viewModel = new CompleteProfileViewModel
            {
                Id = application.Id,
                ArabicName = application.ArabicName,
                EnglishName = application.EnglishName,
                NationalIdNumber = application.NationalIdNumber,
                NationalIdTypeId = application.NationalIdTypeId,
                Nationality = application.Nationality,
                BirthDate = application.BirthDate,
                BirthPlace = application.BirthPlace,
                GenderId = application.GenderId,
                PersonalPhotoPath = application.PersonalPhotoPath,

                SupervisorName = application.Supervisor?.NationalIdNumber ?? application.Supervisor?.TraineeSerialNo,

                Governorate = application.ContactInfo?.Governorate,
                City = application.ContactInfo?.City,
                Street = application.ContactInfo?.Street,

                NationalIdTypes = new SelectList(db.NationalIdTypes.ToList(), "Id", "Name"),
                Genders = new SelectList(db.Genders.ToList(), "Id", "Name"),
                Countries = new SelectList(GetCountries(), "Value", "Text")
            };

            ViewBag.CurrentStatus = application.ApplicationStatus.Name;
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CompleteProfile(CompleteProfileViewModel model)
        {
            int userId = Convert.ToInt32(Session["UserId"]);
            var application = db.GraduateApplications.Include(a => a.ContactInfo).FirstOrDefault(a => a.UserId == userId);

            if (application == null) return HttpNotFound();

            application.ArabicName = model.ArabicName;
            application.EnglishName = model.EnglishName;
            application.NationalIdTypeId = model.NationalIdTypeId;
            application.Nationality = model.Nationality;
            application.BirthDate = model.BirthDate;
            application.BirthPlace = model.BirthPlace;
            application.GenderId = model.GenderId;

            if (application.ContactInfo == null)
            {
                application.ContactInfo = new ContactInfo();
                db.ContactInfos.Add(application.ContactInfo);
            }
            application.ContactInfo.Governorate = model.Governorate;
            application.ContactInfo.City = model.City;
            application.ContactInfo.Street = model.Street;

            if (model.PersonalPhoto != null && model.PersonalPhoto.ContentLength > 0)
            {
                string uploadDir = Server.MapPath("~/Uploads/Trainees/" + application.NationalIdNumber);
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string ext = Path.GetExtension(model.PersonalPhoto.FileName);
                string path = Path.Combine(uploadDir, "PersonalPhoto" + ext);
                model.PersonalPhoto.SaveAs(path);
                application.PersonalPhotoPath = "~/Uploads/Trainees/" + application.NationalIdNumber + "/PersonalPhoto" + ext;
            }

            if (!string.IsNullOrEmpty(model.SupervisorName))
            {
                var sup = db.GraduateApplications.FirstOrDefault(g => g.NationalIdNumber == model.SupervisorName || g.TraineeSerialNo == model.SupervisorName);
                if (sup != null)
                {
                    application.SupervisorId = sup.Id;
                    application.Notes = "";
                }
                else
                {
                    application.Notes = $"المشرف (لم يتم العثور عليه برقم الهوية): {model.SupervisorName}";
                }
            }

 

            // في نهاية دالة CompleteProfile(CompleteProfileViewModel model)
            db.SaveChanges();

            string[] reviewStatuses = { "متدرب غير مستكمل", "طلب جديد", "بانتظار استكمال النواقص" };
            if (application.ApplicationStatus != null && reviewStatuses.Contains(application.ApplicationStatus.Name))
            {
                return RedirectToAction("Step2_Attachments");
            }

 

            TempData["SuccessMessage"] = "تم حفظ بياناتك الأساسية بنجاح.";
            return RedirectToAction("Step2_Attachments");
        }

        [HttpGet]
        public ActionResult CheckSupervisor(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return Json(new { success = false, message = "أدخل الرقم أولاً" }, JsonRequestBehavior.AllowGet);
            var sup = db.GraduateApplications.FirstOrDefault(g => (g.NationalIdNumber == id || g.TraineeSerialNo == id) && g.ApplicationStatus.Name == "محامي مزاول");
            if (sup != null) return Json(new { success = true, name = sup.ArabicName }, JsonRequestBehavior.AllowGet);
            return Json(new { success = false, message = "لم يتم العثور على محامي مزاول بهذا الرقم." }, JsonRequestBehavior.AllowGet);
        }

        // ==========================================
        // المرحلة الثانية: المؤهلات والمرفقات
        // ==========================================
        [HttpGet]
        public ActionResult Step2_Attachments()
        {
            int userId = Convert.ToInt32(Session["UserId"]);
            var application = db.GraduateApplications
                                .Include(a => a.ApplicationStatus)
                                .Include(a => a.Qualifications.Select(q => q.QualificationType))
                                .Include(a => a.Attachments.Select(att => att.AttachmentType))
                                .FirstOrDefault(a => a.UserId == userId);

            if (application == null) return RedirectToAction("Login", "Account");

            var viewModel = new CompleteProfileViewModel
            {
                Id = application.Id,
                Qualifications = application.Qualifications.ToList(),
                Attachments = application.Attachments.ToList(),
                QualificationTypes = new SelectList(db.QualificationTypes.ToList(), "Id", "Name"),
                AttachmentTypes = new SelectList(db.AttachmentTypes.ToList(), "Id", "Name")
            };

            ViewBag.CurrentStatus = application.ApplicationStatus?.Name ?? "";

            // 💡 الآلية الديناميكية الجديدة: جلب المرفقات الإجبارية من الداتابيز 💡
            // هنا نجلب الأنواع الإجبارية (مؤقتاً بالاسم، ويمكنك لاحقاً إضافة حقل IsRequired في جدول AttachmentType لجلبها بدلالته)
            var requiredTypes = db.AttachmentTypes
                .Where(t => t.Name.Contains("محكومية") || t.Name.Contains("عسكري") || t.Name.Contains("مدني") || t.Name.Contains("ديوان"))
                .ToList();

            ViewBag.RequiredTypes = requiredTypes;

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult FinalizeProfile()
        {
            int userId = Convert.ToInt32(Session["UserId"]);
            var application = db.GraduateApplications
                .Include(a => a.ApplicationStatus)
                .Include(a => a.Attachments) // جلب المرفقات الحالية
                .FirstOrDefault(a => a.UserId == userId);

            if (application != null)
            {
                string uploadDir = Server.MapPath("~/Uploads/Trainees/" + application.NationalIdNumber);
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                // 💡 السحر هنا: استقبال الملفات ديناميكياً بناءً على الـ ID الخاص بنوع المرفق
                var requiredTypes = db.AttachmentTypes
                    .Where(t => t.Name.Contains("محكومية") || t.Name.Contains("عسكري") || t.Name.Contains("مدني") || t.Name.Contains("ديوان"))
                    .ToList();

                foreach (var type in requiredTypes)
                {
                    // الحقل في الواجهة سيكون اسمه: file_1 أو file_2 بناءً على الـ ID
                    var file = Request.Files["file_" + type.Id];

                    if (file != null && file.ContentLength > 0)
                    {
                        string ext = Path.GetExtension(file.FileName);
                        string fileName = $"Req_{type.Id}_{Guid.NewGuid()}{ext}";
                        string path = Path.Combine(uploadDir, fileName);
                        file.SaveAs(path);

                        // إذا كان الخريج قد رفع نفس النوع مسبقاً (ويريد تحديثه)، نقوم بحذفه من الداتابيز لتجنب التكرار
                        var oldAttachment = application.Attachments.FirstOrDefault(a => a.AttachmentTypeId == type.Id);
                        if (oldAttachment != null)
                        {
                            db.Attachments.Remove(oldAttachment);
                        }

                        // إضافة المرفق الجديد
                        db.Attachments.Add(new Attachment
                        {
                            GraduateApplicationId = application.Id,
                            AttachmentTypeId = type.Id,
                            FilePath = "~/Uploads/Trainees/" + application.NationalIdNumber + "/" + fileName,
                            OriginalFileName = file.FileName,
                            UploadDate = DateTime.Now
                        });
                    }
                }

                // تغيير حالة الطلب للطلاب الجدد ليتم مراجعتهم
                string[] reviewStatuses = { "متدرب غير مستكمل", "طلب جديد", "بانتظار استكمال النواقص" };
                if (application.ApplicationStatus != null && reviewStatuses.Contains(application.ApplicationStatus.Name))
                {
                    var newStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "قيد المراجعة المبدئية" || s.Name == "قيد المراجعة");
                    if (newStatus != null) application.ApplicationStatusId = newStatus.Id;
                }

                db.SaveChanges();
            }

            TempData["SuccessMessage"] = "تم استكمال ورفع كافة بياناتك بنجاح. ملفك الآن قيد المراجعة لدى شؤون المتدربين.";
            return RedirectToAction("Index", "Dashboard");
        }
        // ==========================================
        // دوال الإضافة والحذف
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddQualification(CompleteProfileViewModel model)
        {
            var userId = Convert.ToInt32(Session["UserId"]);
            var app = db.GraduateApplications.FirstOrDefault(g => g.UserId == userId);

            if (app != null && model.NewQualification != null && !string.IsNullOrEmpty(model.NewQualification.UniversityName))
            {
                db.Qualifications.Add(new Qualification
                {
                    GraduateApplicationId = app.Id,
                    QualificationTypeId = model.NewQualification.QualificationTypeId,
                    UniversityName = model.NewQualification.UniversityName,
                    GraduationYear = model.NewQualification.GraduationYear,
                    GradePercentage = model.NewQualification.GradePercentage,
                    Faculty = "غير محدد",
                    Specialization = "غير محدد"
                });
                db.SaveChanges();
                TempData["SuccessMessage"] = "تمت إضافة المؤهل بنجاح.";
            }
            else
            {
                TempData["ErrorMessage"] = "يرجى تعبئة جميع الحقول المطلوبة للمؤهل.";
            }
            return RedirectToAction("Step2_Attachments");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadAttachment(CompleteProfileViewModel model)
        {
            var userId = Convert.ToInt32(Session["UserId"]);
            var application = db.GraduateApplications.FirstOrDefault(g => g.UserId == userId);

            if (application != null && model.NewAttachment != null && model.NewAttachment.File != null && model.NewAttachment.File.ContentLength > 0 && model.NewAttachment.AttachmentTypeId > 0)
            {
                string uploadDir = Server.MapPath("~/Uploads/Trainees/" + application.NationalIdNumber + "/Attachments");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(model.NewAttachment.File.FileName);
                string filePath = Path.Combine(uploadDir, fileName);

                model.NewAttachment.File.SaveAs(filePath);

                db.Attachments.Add(new Attachment
                {
                    GraduateApplicationId = application.Id,
                    AttachmentTypeId = model.NewAttachment.AttachmentTypeId,
                    OriginalFileName = model.NewAttachment.File.FileName,
                    FilePath = "~/Uploads/Trainees/" + application.NationalIdNumber + "/Attachments/" + fileName,
                    UploadDate = DateTime.Now
                });

                db.SaveChanges();
                TempData["SuccessMessage"] = "تم رفع المرفق وحفظه بنجاح.";
            }
            return RedirectToAction("Step2_Attachments");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteQualification(int qualificationId)
        {
            var userId = Convert.ToInt32(Session["UserId"]);
            var app = db.GraduateApplications.FirstOrDefault(g => g.UserId == userId);
            var qual = db.Qualifications.Find(qualificationId);

            if (qual != null && app != null && qual.GraduateApplicationId == app.Id)
            {
                db.Qualifications.Remove(qual);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم حذف المؤهل بنجاح.";
            }
            return RedirectToAction("Step2_Attachments");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteAttachment(int attachmentId)
        {
            var userId = Convert.ToInt32(Session["UserId"]);
            var app = db.GraduateApplications.FirstOrDefault(g => g.UserId == userId);
            var attachment = db.Attachments.Find(attachmentId);

            if (attachment != null && app != null && attachment.GraduateApplicationId == app.Id)
            {
                if (!string.IsNullOrEmpty(attachment.FilePath))
                {
                    var physicalPath = Server.MapPath(attachment.FilePath);
                    if (System.IO.File.Exists(physicalPath)) System.IO.File.Delete(physicalPath);
                }

                db.Attachments.Remove(attachment);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم حذف المرفق بنجاح.";
            }
            return RedirectToAction("Step2_Attachments");
        }

        [HttpGet]
        public ActionResult GetAttachmentFile(int id)
        {
            var userId = Convert.ToInt32(Session["UserId"]);
            var app = db.GraduateApplications.FirstOrDefault(g => g.UserId == userId);
            var attachment = db.Attachments.Find(id);

            if (attachment == null || app == null || attachment.GraduateApplicationId != app.Id)
                return HttpNotFound("لا تملك الصلاحية لعرض هذا الملف.");

            var physicalPath = Server.MapPath(attachment.FilePath);
            if (!System.IO.File.Exists(physicalPath))
                return HttpNotFound("الملف غير موجود على الخادم.");

            string mimeType = MimeMapping.GetMimeMapping(physicalPath);
            return File(physicalPath, mimeType);
        }

        private List<SelectListItem> GetCountries() { return new List<SelectListItem> { new SelectListItem { Text = "دولة فلسطين", Value = "دولة فلسطين" }, new SelectListItem { Text = "مصر", Value = "مصر" }, new SelectListItem { Text = "الأردن", Value = "الأردن" } }; }

        [HttpGet]
        public ActionResult PrintApplicationForm(int id)
        {
            int currentUserId = Convert.ToInt32(Session["UserId"]);

            var application = db.GraduateApplications.AsNoTracking()
                .Include(a => a.Gender)
                .Include(a => a.NationalIdType)
                .Include(a => a.ApplicationStatus)
                .Include(a => a.ContactInfo)
                .Include(a => a.Qualifications.Select(q => q.QualificationType))
                .Include(a => a.Attachments.Select(att => att.AttachmentType))
                .Include(a => a.Supervisor)
                .FirstOrDefault(a => a.Id == id && a.UserId == currentUserId);

            if (application == null) return HttpNotFound("لا تملك صلاحية عرض هذا الملف.");

            ViewBag.BoardMembers = db.BoardMembers.Where(b => b.IsActive).OrderBy(b => b.DisplayOrder).ToList();
            return View("~/Areas/Admin/Views/GraduateApplications/PrintApplicationForm.cshtml", application);
        }

        [HttpGet]
        public ActionResult PrintReport(int id)
        {
            int currentUserId = Convert.ToInt32(Session["UserId"]);

            var application = db.GraduateApplications.AsNoTracking()
                .Include(a => a.ApplicationStatus)
                .Include(a => a.ContactInfo)
                .Include(a => a.Supervisor)
                .Include(a => a.Gender)
                .Include(a => a.NationalIdType)
                .Include(a => a.Qualifications.Select(q => q.QualificationType))
                .FirstOrDefault(a => a.Id == id && a.UserId == currentUserId);

            if (application == null) return HttpNotFound("لا تملك صلاحية عرض هذا الملف أو أنه غير موجود.");

            return View("~/Areas/Admin/Views/GraduateApplications/PrintReport.cshtml", application);
        }

        // ==========================================
        // 💡 عرض البطاقة الرقمية للمحامي (Digital ID Card)
        // ==========================================
        [HttpGet]
        public ActionResult DigitalCard()
        {
            if (Session["UserId"] == null) return RedirectToAction("Login", "Account");
            int userId = Convert.ToInt32(Session["UserId"]);

            var application = db.GraduateApplications
                                .Include(a => a.ApplicationStatus)
                                .FirstOrDefault(a => a.UserId == userId);

            if (application == null) return RedirectToAction("Login", "Account");

            // رابط التحقق الذي سيظهر عند مسح الـ QR Code
            string verificationUrl = Url.Action("Verify", "Public", new { area = "", id = application.NationalIdNumber }, Request.Url.Scheme);
            ViewBag.VerificationUrl = verificationUrl;

            return View(application);
        }
        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}