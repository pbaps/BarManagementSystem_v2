using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using BarManagementSystem_v2.ViewModels;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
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
    public class GraduateApplicationsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        #region 1. العرض والتفاصيل (Index & Details)
        // ==================================================================
        public ActionResult Index(string searchTerm)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var excludedStatuses = new List<string> {
                "محامي مزاول", "محامي غير مزاول", "محامي متقاعد",
                "محامي متوفي", "محامي مشطوب", "محامي موظف", "محامي موقوف",
                "متدرب مقيد", "متدرب موقوف"
            };

            var query = db.GraduateApplications.AsNoTracking()
                .Include(a => a.ApplicationStatus)
                .Where(a => a.ApplicationStatus != null && !excludedStatuses.Contains(a.ApplicationStatus.Name));

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(a =>
                    a.ArabicName.Contains(searchTerm) ||
                    a.NationalIdNumber.Contains(searchTerm)
                );
            }

            var applications = query.OrderByDescending(a => a.SubmissionDate).ToList();
            ViewBag.SearchTerm = searchTerm;

            return View(applications);
        }

        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var application = db.GraduateApplications.AsNoTracking()
                .Include(a => a.Gender)
                .Include(a => a.NationalIdType)
                .Include(a => a.ApplicationStatus)
                .Include(a => a.ContactInfo)
                .Include(a => a.Qualifications.Select(q => q.QualificationType))
                .Include(a => a.Attachments.Select(att => att.AttachmentType))
                // .Include(a => a.Supervisor) // قم بفك التعليق إذا تم ربط جدول Supervisor
                .FirstOrDefault(a => a.Id == id);

            if (application == null) return HttpNotFound();

            ViewBag.QualificationTypes = new SelectList(db.QualificationTypes.OrderBy(t => t.Name).ToList(), "Id", "Name");
            ViewBag.AttachmentTypes = new SelectList(db.AttachmentTypes.OrderBy(t => t.Name).ToList(), "Id", "Name");

            return View(application);
        }
        #endregion

        #region 2. دورة العمل الإدارية (Workflow Actions)
        // ==================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitDecision(int id, string decision, string notes)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var application = db.GraduateApplications.Find(id);
            if (application == null) return HttpNotFound();

            string oldStatus = application.ApplicationStatus?.Name ?? "N/A";
            string newStatusName = "";

            if (decision == "Return")
            {
                if (string.IsNullOrWhiteSpace(notes))
                {
                    TempData["ErrorMessage"] = "يجب كتابة ملاحظات النواقص عند الإعادة.";
                    return RedirectToAction("Details", new { id = id });
                }

                var returnStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "بانتظار استكمال النواقص");
                if (returnStatus != null)
                {
                    application.ApplicationStatusId = returnStatus.Id;
                    newStatusName = returnStatus.Name;
                    TempData["SuccessMessage"] = "تم إعادة الطلب للمتدرب لاستكمال النواقص.";
                }
            }
            else if (decision == "Reject")
            {
                if (string.IsNullOrWhiteSpace(notes))
                {
                    TempData["ErrorMessage"] = "يجب كتابة سبب الرفض.";
                    return RedirectToAction("Details", new { id = id });
                }

                var rejectStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "مرفوض");
                if (rejectStatus != null)
                {
                    application.ApplicationStatusId = rejectStatus.Id;
                    newStatusName = rejectStatus.Name;
                    TempData["SuccessMessage"] = "تم رفض الطلب نهائياً.";
                }
            }

            application.Notes = notes;
            db.SaveChanges();

            AuditService.LogAction("Employee Decision", "GraduateApplications", $"App ID {id}: {oldStatus} -> {newStatusName}. Notes: {notes}");
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult InitialApprove(int id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Approve"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var application = db.GraduateApplications.Find(id);
            if (application == null) return HttpNotFound();

            // تحقق من تعيين المشرف أولاً
            if (application.SupervisorId == null || application.SupervisorId == 0)
            {
                TempData["ErrorMessage"] = "لا يمكن منح الموافقة المبدئية قبل تعيين محامي مشرف.";
                return RedirectToAction("Details", new { id = id });
            }

            var nextStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "بانتظار رفع النموذج الموقع");
            if (nextStatus != null)
            {
                application.ApplicationStatusId = nextStatus.Id;
                db.SaveChanges();
                AuditService.LogAction("Workflow", "GraduateApplications", $"App ID {id}: Initial Approval granted.");
                TempData["SuccessMessage"] = "تمت الموافقة المبدئية. يمكن الآن طباعة النموذج لتوقيعه من المشرف.";
            }

            return RedirectToAction("Details", new { id = id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadSignedForm(int id, HttpPostedFileBase SignedFormFile)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var application = db.GraduateApplications.Find(id);
            if (application == null) return HttpNotFound();

            if (SignedFormFile != null && SignedFormFile.ContentLength > 0)
            {
                string filePath = SaveFile(SignedFormFile, "SignedForms");
                var attachmentType = db.AttachmentTypes.FirstOrDefault(t => t.Name.Contains("نموذج التدريب الموقع"));
                int typeId = attachmentType != null ? attachmentType.Id : 1;

                db.Attachments.Add(new Attachment
                {
                    GraduateApplicationId = application.Id,
                    AttachmentTypeId = typeId,
                    FilePath = filePath,
                    OriginalFileName = "نموذج_التدريب_الموقع.pdf",
                    UploadDate = DateTime.Now
                });

                var nextStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "بانتظار الاعتماد النهائي");
                if (nextStatus != null) application.ApplicationStatusId = nextStatus.Id;

                db.SaveChanges();
                AuditService.LogAction("Workflow", "GraduateApplications", $"App ID {id}: Signed form uploaded.");
                TempData["SuccessMessage"] = "تم رفع النموذج الموقع. الطلب الآن بانتظار اعتماد رئيس اللجنة.";
            }
            else
            {
                TempData["ErrorMessage"] = "الرجاء اختيار ملف النموذج لرفعه.";
            }

            return RedirectToAction("Details", new { id = id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult FinalApprove(int id)
        {
            if (!PermissionHelper.HasPermission("Committee_FinalApprove"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var application = db.GraduateApplications.Find(id);
            if (application == null) return HttpNotFound();

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 💡 التعديل: قراءة قيمة رسوم التدريب من النظام (افتراضياً 200)
                    var feeSetting = db.SystemSettings.FirstOrDefault(s => s.SettingKey == "TrainingFeeAmount");
                    decimal trainingFee = feeSetting != null ? Convert.ToDecimal(feeSetting.SettingValue) : 200;

                    // 💡 إذا كانت رسوم التدريب صفر (معفاة)، نقوم بالتقييد فوراً!
                    if (trainingFee <= 0)
                    {
                        var finalStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب مقيد");
                        if (finalStatus != null)
                        {
                            application.ApplicationStatusId = finalStatus.Id;
                            application.TrainingStartDate = DateTime.Now;
                            if (string.IsNullOrEmpty(application.TraineeSerialNo))
                                application.TraineeSerialNo = $"T-{DateTime.Now.Year}-{application.Id}";
                        }
                        db.SaveChanges();
                        transaction.Commit();
                        TempData["SuccessMessage"] = "تم الاعتماد النهائي! نظراً لعدم وجود رسوم تدريب مفعلة، تم تقييد المتدرب مباشرة بنجاح.";
                        return RedirectToAction("Details", new { id = id });
                    }

                    // 1. إعداد حالة الدفع (إذا كان هناك رسوم)
                    var paymentStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "بانتظار دفع الرسوم" || s.Name == "بانتظار الدفع");
                    if (paymentStatus != null) application.ApplicationStatusId = paymentStatus.Id;

                    // 2. التأكد من وجود "رسوم التدريب" في النظام المالي
                    var feeType = db.FeeTypes.FirstOrDefault(f => f.Name.Contains("رسوم تدريب") || f.Name.Contains("رسوم التدريب"));
                    if (feeType == null)
                    {
                        var defaultBank = db.BankAccounts.FirstOrDefault(b => b.IsActive) ?? db.BankAccounts.FirstOrDefault();
                        var defaultRev = db.Accounts.FirstOrDefault(a => a.Code.StartsWith("4")) ?? db.Accounts.FirstOrDefault();

                        feeType = new FeeType
                        {
                            Name = "رسوم التدريب",
                            DefaultAmount = trainingFee,
                            IsActive = true,
                            BankAccountId = defaultBank?.Id ?? 1,
                            RevenueAccountId = defaultRev?.Id ?? 1
                        };
                        db.FeeTypes.Add(feeType);
                        db.SaveChanges(); // حفظ نوع الرسم ليأخذ Id
                    }
                    else
                    {
                        // تحديث المبلغ ليتطابق مع الإعدادات
                        feeType.DefaultAmount = trainingFee;
                        db.Entry(feeType).State = EntityState.Modified;
                    }

                    // 3. إصدار قسيمة الدفع (Voucher) آلياً
                    var voucher = new PaymentVoucher
                    {
                        GraduateApplicationId = application.Id,
                        CheckNumber = application.ArabicName,
                        TotalAmount = feeType.DefaultAmount,
                        IssueDate = DateTime.Now,
                        ExpiryDate = DateTime.Now.AddDays(30), // صلاحية القسيمة شهر

                        // 💡 التعديل هنا: إنشاء القسيمة כمسودة لتتم مراجعتها أولاً
                        Status = "مسودة",

                        IssuedByUserName = User.Identity.Name,
                        PaymentMethod = "إيداع بنكي",
                        VoucherDetails = new List<VoucherDetail>
                        {
                            new VoucherDetail
                            {
                                FeeTypeId = feeType.Id,
                                Amount = feeType.DefaultAmount,
                                Description = "رسوم التسجيل في سجل المحامين المتدربين",
                                BankAccountId = feeType.BankAccountId
                            }
                        }
                    };
                    db.PaymentVouchers.Add(voucher);
                    db.SaveChanges(); // حفظ القسيمة

                    transaction.Commit();
                    AuditService.LogAction("Workflow", "GraduateApplications", $"App ID {id}: Final Approval granted. Training Fee Voucher generated.");
                    TempData["SuccessMessage"] = "تم الاعتماد النهائي وإصدار قسيمة الدفع (رسوم التدريب) بنجاح. الملف الآن في عهدة المالية.";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "حدث خطأ أثناء إصدار القسيمة: " + ex.Message;
                }
            }

            return RedirectToAction("Details", new { id = id });
        }


        #endregion

        #region 3. الإنشاء والتعديل (Create & Edit)
        // ==================================================================
        public ActionResult Create(string nationalId = null)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Add"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var viewModel = new GraduateApplicationViewModel
            {
                NewQualification = new Qualification(),
                Genders = new SelectList(db.Genders, "Id", "Name"),
                NationalIdTypes = new SelectList(db.NationalIdTypes, "Id", "Name"),
                ApplicationStatuses = new SelectList(db.ApplicationStatuses, "Id", "Name"),
                Countries = new SelectList(GetCountries(), "Value", "Text"),
                Governorates = new SelectList(GetPalestinianGovernorates(), "Value", "Text"),
                QualificationTypes = new SelectList(db.QualificationTypes.OrderBy(t => t.Name).ToList(), "Id", "Name"),
                AttachmentTypes = new SelectList(db.AttachmentTypes.OrderBy(t => t.Name).ToList(), "Id", "Name")
            };

            if (!string.IsNullOrWhiteSpace(nationalId))
            {
                var examApp = db.ExamApplications
                    .OrderByDescending(e => e.ApplicationDate)
                    .FirstOrDefault(e => e.NationalIdNumber == nationalId);

                if (examApp != null)
                {
                    viewModel.ArabicName = examApp.FullName;
                    viewModel.NationalIdNumber = examApp.NationalIdNumber;
                    viewModel.BirthDate = examApp.BirthDate;
                    TempData["InfoMessage"] = "تم العثور على بيانات من سجل الامتحان.";
                }
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(GraduateApplicationViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Add"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                var application = new GraduateApplication
                {
                    ArabicName = viewModel.ArabicName,
                    EnglishName = viewModel.EnglishName,
                    NationalIdNumber = viewModel.NationalIdNumber,
                    NationalIdTypeId = viewModel.NationalIdTypeId,
                    BirthDate = viewModel.BirthDate,
                    BirthPlace = viewModel.BirthPlace,
                    Nationality = viewModel.Nationality,
                    GenderId = viewModel.GenderId,
                    ApplicationStatusId = viewModel.ApplicationStatusId,
                    SupervisorId = viewModel.SupervisorId,
                    SubmissionDate = DateTime.Now,
                    ContactInfo = viewModel.ContactInfo
                };

                if (viewModel.PersonalPhotoFile != null && viewModel.PersonalPhotoFile.ContentLength > 0)
                {
                    application.PersonalPhotoPath = SaveFile(viewModel.PersonalPhotoFile, "PersonalPhotos");
                }

                var examApp = db.ExamApplications.OrderByDescending(e => e.ApplicationDate).FirstOrDefault(e => e.NationalIdNumber == viewModel.NationalIdNumber);
                if (examApp != null) application.ExamApplicationId = examApp.Id;

                db.GraduateApplications.Add(application);
                db.SaveChanges();

                if (examApp != null) TransferDataFromExam(application.Id, examApp.Id);

                AuditService.LogAction("Create", "GraduateApplications", $"Application for '{application.ArabicName}' created.");
                TempData["SuccessMessage"] = "تمت إضافة الطلب بنجاح.";
                return RedirectToAction("Details", new { id = application.Id });
            }

            viewModel.Genders = new SelectList(db.Genders, "Id", "Name", viewModel.GenderId);
            viewModel.NationalIdTypes = new SelectList(db.NationalIdTypes, "Id", "Name", viewModel.NationalIdTypeId);
            viewModel.ApplicationStatuses = new SelectList(db.ApplicationStatuses, "Id", "Name", viewModel.ApplicationStatusId);
            viewModel.Countries = new SelectList(GetCountries(), "Value", "Text", viewModel.Nationality);
            viewModel.Governorates = new SelectList(GetPalestinianGovernorates(), "Value", "Text", viewModel.ContactInfo?.Governorate);
            return View(viewModel);
        }

        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var application = db.GraduateApplications.Include(a => a.ContactInfo).FirstOrDefault(a => a.Id == id);
            if (application == null) return HttpNotFound();

            var viewModel = new GraduateApplicationViewModel
            {
                Id = application.Id,
                ArabicName = application.ArabicName,
                EnglishName = application.EnglishName,
                NationalIdNumber = application.NationalIdNumber,
                NationalIdTypeId = application.NationalIdTypeId,
                BirthDate = application.BirthDate,
                BirthPlace = application.BirthPlace,
                Nationality = application.Nationality,
                GenderId = application.GenderId,
                ApplicationStatusId = application.ApplicationStatusId,
                ContactInfo = application.ContactInfo ?? new ContactInfo { Id = application.Id },
                BankName = application.BankName,
                BankBranch = application.BankBranch,
                AccountNumber = application.AccountNumber,
                Iban = application.Iban,


                TrainingStartDate = application.TrainingStartDate,
                TrainingEndDate = application.TrainingEndDate,
                PracticeStartDate = application.PracticeStartDate,
                TraineeSerialNo = application.TraineeSerialNo,
                OfficeName = application.OfficeName,
                OfficeCity = application.OfficeCity,
                OfficeStreet = application.OfficeStreet,
                OfficePhone = application.OfficePhone,
                OfficeMobile = application.OfficeMobile,




                Genders = new SelectList(db.Genders, "Id", "Name", application.GenderId),
                NationalIdTypes = new SelectList(db.NationalIdTypes, "Id", "Name", application.NationalIdTypeId),
                Countries = new SelectList(GetCountries(), "Value", "Text", application.Nationality),
                Governorates = new SelectList(GetPalestinianGovernorates(), "Value", "Text", application.ContactInfo?.Governorate),
                ApplicationStatuses = new SelectList(db.ApplicationStatuses, "Id", "Name", application.ApplicationStatusId)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(GraduateApplicationViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                var appInDb = db.GraduateApplications.Include(a => a.ContactInfo).FirstOrDefault(a => a.Id == viewModel.Id);
                if (appInDb == null) return HttpNotFound();

                appInDb.ArabicName = viewModel.ArabicName;
                appInDb.EnglishName = viewModel.EnglishName;
                appInDb.NationalIdNumber = viewModel.NationalIdNumber;
                appInDb.NationalIdTypeId = viewModel.NationalIdTypeId;
                appInDb.BirthDate = viewModel.BirthDate;
                appInDb.BirthPlace = viewModel.BirthPlace;
                appInDb.Nationality = viewModel.Nationality;
                appInDb.GenderId = viewModel.GenderId;
                if (viewModel.ApplicationStatusId > 0) appInDb.ApplicationStatusId = viewModel.ApplicationStatusId;

                if (viewModel.PersonalPhotoFile != null && viewModel.PersonalPhotoFile.ContentLength > 0)
                {
                    appInDb.PersonalPhotoPath = SaveFile(viewModel.PersonalPhotoFile, "PersonalPhotos");
                }

                appInDb.BankName = viewModel.BankName;
                appInDb.BankBranch = viewModel.BankBranch;
                appInDb.AccountNumber = viewModel.AccountNumber;
                appInDb.Iban = viewModel.Iban;

                appInDb.TrainingStartDate = viewModel.TrainingStartDate;
                appInDb.TrainingEndDate = viewModel.TrainingEndDate;
                appInDb.PracticeStartDate = viewModel.PracticeStartDate;
                appInDb.TraineeSerialNo = viewModel.TraineeSerialNo;
                appInDb.OfficeName = viewModel.OfficeName;
                appInDb.OfficeCity = viewModel.OfficeCity;
                appInDb.OfficeStreet = viewModel.OfficeStreet;
                appInDb.OfficePhone = viewModel.OfficePhone;
                appInDb.OfficeMobile = viewModel.OfficeMobile;

                if (appInDb.ContactInfo == null)
                {
                    viewModel.ContactInfo.Id = appInDb.Id;
                    db.ContactInfos.Add(viewModel.ContactInfo);
                }
                else
                {
                    appInDb.ContactInfo.Governorate = viewModel.ContactInfo.Governorate;
                    appInDb.ContactInfo.City = viewModel.ContactInfo.City;
                    appInDb.ContactInfo.Street = viewModel.ContactInfo.Street;
                    appInDb.ContactInfo.MobileNumber = viewModel.ContactInfo.MobileNumber;
                    appInDb.ContactInfo.Email = viewModel.ContactInfo.Email;
                }

                db.Entry(appInDb).State = EntityState.Modified;
                db.SaveChanges();

                AuditService.LogAction("Edit", "GraduateApplications", $"Updated profile for {appInDb.ArabicName}");
                TempData["SuccessMessage"] = "تم حفظ التعديلات بنجاح.";
                return RedirectToAction("Details", new { id = viewModel.Id });
            }

            viewModel.Genders = new SelectList(db.Genders, "Id", "Name", viewModel.GenderId);
            viewModel.NationalIdTypes = new SelectList(db.NationalIdTypes, "Id", "Name", viewModel.NationalIdTypeId);
            viewModel.Countries = new SelectList(GetCountries(), "Value", "Text", viewModel.Nationality);
            viewModel.Governorates = new SelectList(GetPalestinianGovernorates(), "Value", "Text", viewModel.ContactInfo?.Governorate);
            viewModel.ApplicationStatuses = new SelectList(db.ApplicationStatuses, "Id", "Name", viewModel.ApplicationStatusId);
            return View(viewModel);
        }
        #endregion

        #region 4. إدارة المؤهلات والمرفقات
        // ==================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddQualification(GraduateApplicationViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (viewModel.Id <= 0) return RedirectToAction("Index");

            var qualification = new Qualification
            {
                GraduateApplicationId = viewModel.Id,
                QualificationTypeId = viewModel.NewQualification.QualificationTypeId,
                UniversityName = viewModel.NewQualification.UniversityName,
                Faculty = viewModel.NewQualification.Faculty,
                Specialization = viewModel.NewQualification.Specialization,
                GraduationYear = viewModel.NewQualification.GraduationYear,
                GradePercentage = viewModel.NewQualification.GradePercentage
            };

            if (qualification.QualificationTypeId > 0 && !string.IsNullOrEmpty(qualification.UniversityName))
            {
                db.Qualifications.Add(qualification);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تمت إضافة المؤهل بنجاح.";
            }
            return RedirectToAction("Details", new { id = viewModel.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteQualification(int qualificationId, int applicationId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Delete"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var qualification = db.Qualifications.Find(qualificationId);
            if (qualification != null)
            {
                db.Qualifications.Remove(qualification);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم حذف المؤهل.";
            }
            return RedirectToAction("Details", new { id = applicationId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddAttachment(GraduateApplicationViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (viewModel.NewAttachmentFile != null && viewModel.NewAttachmentFile.ContentLength > 0 && viewModel.NewAttachmentTypeId.HasValue)
            {
                string filePath = SaveFile(viewModel.NewAttachmentFile, $"Attachments/{viewModel.Id}");
                var attachment = new Attachment
                {
                    GraduateApplicationId = viewModel.Id,
                    AttachmentTypeId = viewModel.NewAttachmentTypeId.Value,
                    FilePath = filePath,
                    OriginalFileName = Path.GetFileName(viewModel.NewAttachmentFile.FileName),
                    UploadDate = DateTime.Now
                };
                db.Attachments.Add(attachment);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم رفع المرفق بنجاح.";
            }
            return RedirectToAction("Details", new { id = viewModel.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteAttachment(int attachmentId, int applicationId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Delete"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var attachment = db.Attachments.Find(attachmentId);
            if (attachment != null)
            {
                try
                {
                    var physicalPath = Server.MapPath(attachment.FilePath);
                    if (System.IO.File.Exists(physicalPath)) System.IO.File.Delete(physicalPath);
                }
                catch { }

                db.Attachments.Remove(attachment);
                db.SaveChanges();
                TempData["SuccessMessage"] = "تم حذف المرفق.";
            }
            return RedirectToAction("Details", new { id = applicationId });
        }

        public ActionResult GetAttachment(int id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var attachment = db.Attachments.Find(id);
            if (attachment == null || string.IsNullOrEmpty(attachment.FilePath)) return HttpNotFound();

            var physicalPath = Server.MapPath(attachment.FilePath);
            if (!System.IO.File.Exists(physicalPath)) return HttpNotFound("الملف غير موجود على السيرفر.");

            string contentType = MimeMapping.GetMimeMapping(physicalPath);
            return File(physicalPath, contentType);
        }
        #endregion

        #region 5. تعيين المشرفين (Supervisors)
        // ==================================================================
        [HttpGet]
        public JsonResult SearchSupervisors(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return Json(new { success = false, message = "الرجاء إدخال اسم للبحث." }, JsonRequestBehavior.AllowGet);

            var candidates = db.GraduateApplications.AsNoTracking()
                .Include(g => g.ApplicationStatus)
                .Where(g => g.ArabicName.Contains(searchTerm) ||
                            g.NationalIdNumber.Contains(searchTerm) ||
                            g.MembershipId.Contains(searchTerm) ||
                            g.Id.ToString() == searchTerm)
                .Take(20)
                .ToList();

            if (!candidates.Any())
                return Json(new { success = false, message = "لا توجد نتائج مطابقة." }, JsonRequestBehavior.AllowGet);

            var resultList = new List<object>();
            using (var svc = new SupervisorService())
            {
                foreach (var lawyer in candidates)
                {
                    var check = svc.CheckEligibility(lawyer.Id);
                    string displayDate = lawyer.PracticeStartDate.HasValue
                        ? lawyer.PracticeStartDate.Value.ToString("yyyy-MM-dd")
                        : lawyer.SubmissionDate.ToString("yyyy-MM-dd") + " (تاريخ انتساب)";

                    resultList.Add(new
                    {
                        id = lawyer.Id,
                        name = lawyer.ArabicName,
                        practiceDate = displayDate,
                        isEligible = check.IsEligible,
                        ineligibilityReason = check.Message
                    });
                }
            }

            return Json(new { success = true, supervisors = resultList }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignSupervisor(int applicationId, int? supervisorId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var graduateApp = db.GraduateApplications.Find(applicationId);
            if (graduateApp == null) return HttpNotFound();

            if (!supervisorId.HasValue)
            {
                TempData["ErrorMessage"] = "لم يتم التعرف على المشرف.";
                return RedirectToAction("Details", new { id = applicationId });
            }

            using (var svc = new SupervisorService())
            {
                var check = svc.CheckEligibility(supervisorId.Value);
                if (!check.IsEligible)
                {
                    TempData["ErrorMessage"] = $"فشل تعيين المشرف: {check.Message}";
                    return RedirectToAction("Details", new { id = applicationId });
                }
            }

            graduateApp.SupervisorId = supervisorId.Value;
            db.SaveChanges();

            AuditService.LogAction("Assign Supervisor", "GraduateApplications", $"Supervisor ID {supervisorId.Value} assigned to App ID {applicationId}.");
            TempData["SuccessMessage"] = "تم تعيين المشرف بنجاح.";

            return RedirectToAction("Details", new { id = applicationId });
        }
        #endregion


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadPaymentReceipt(int id, HttpPostedFileBase ReceiptFile)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var application = db.GraduateApplications.Find(id);
            if (application == null) return HttpNotFound();

            if (ReceiptFile != null && ReceiptFile.ContentLength > 0)
            {
                // 1. حفظ ملف الإيصال
                string filePath = SaveFile(ReceiptFile, "BankReceipts");
                var attachmentType = db.AttachmentTypes.FirstOrDefault(t => t.Name.Contains("إيصال"));
                int typeId = attachmentType != null ? attachmentType.Id : 1;

                db.Attachments.Add(new Attachment
                {
                    GraduateApplicationId = application.Id,
                    AttachmentTypeId = typeId,
                    FilePath = filePath,
                    OriginalFileName = "إيصال_دفع_رسوم_التدريب.jpg",
                    UploadDate = DateTime.Now
                });

                // 2. ترقية الحالة إلى "متدرب مقيد" وتوثيق تاريخ البدء
                var finalStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب مقيد");
                if (finalStatus != null)
                {
                    application.ApplicationStatusId = finalStatus.Id;

                    // 💡 هنا التريك: يبدأ التدريب رسمياً من تاريخ اعتماد الإيصال 💡
                    application.TrainingStartDate = DateTime.Now;

                    // توليد رقم المتدرب آلياً إذا لم يكن موجوداً
                    if (string.IsNullOrEmpty(application.TraineeSerialNo))
                        application.TraineeSerialNo = $"T-{DateTime.Now.Year}-{application.Id}";
                }

                db.SaveChanges();
                AuditService.LogAction("Workflow", "GraduateApplications", $"App ID {id}: Receipt uploaded, trainee registered.");
                TempData["SuccessMessage"] = "تم رفع الإيصال وتقييد المتدرب بنجاح! بدأ التدريب رسمياً من تاريخ اليوم.";
            }
            else
            {
                TempData["ErrorMessage"] = "الرجاء اختيار ملف الإيصال أولاً.";
            }

            return RedirectToAction("Details", new { id = id });
        }

        #region 6. الطباعة والتقارير (Printing)
        // ==================================================================
        public ActionResult PrintApplicationForm(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var application = db.GraduateApplications.AsNoTracking()
                .Include(a => a.Gender)
                .Include(a => a.NationalIdType)
                .Include(a => a.ApplicationStatus)
                .Include(a => a.ContactInfo)
                .Include(a => a.Qualifications.Select(q => q.QualificationType))
                .Include(a => a.Attachments.Select(att => att.AttachmentType))
                // .Include(a => a.Supervisor)
                .FirstOrDefault(a => a.Id == id);

            if (application == null) return HttpNotFound();
            // جلب الأعضاء الفعالين فقط، مرتبين حسب الأولوية التي حددها الإدمن
            ViewBag.BoardMembers = db.BoardMembers.Where(b => b.IsActive).OrderBy(b => b.DisplayOrder).ToList();
            // 💡 تم التعديل هنا: نرسل الكائن مباشرة ليتطابق مع ملف الـ HTML الخاص بالطباعة
            return View(application);
        }

        public ActionResult PrintReport(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var application = db.GraduateApplications.AsNoTracking()
                .Include(a => a.Gender)
                .Include(a => a.NationalIdType)
                .Include(a => a.ContactInfo)
                .Include(a => a.ApplicationStatus)
                .Include(a => a.Qualifications.Select(q => q.QualificationType))
                // .Include(a => a.Supervisor)
                .FirstOrDefault(a => a.Id == id);

            if (application == null) return HttpNotFound();
            return View(application);
        }
        #endregion

        #region 7. دوال مساعدة (Helpers)
        // ==================================================================
        // ==================================================================
        private void TransferDataFromExam(int graduateAppId, int examAppId)
        {
            try
            {
                var examApp = db.ExamApplications.Include(e => e.Qualifications).FirstOrDefault(e => e.Id == examAppId);
                var gradApp = db.GraduateApplications.Find(graduateAppId);

                if (examApp == null || gradApp == null) return;

                // 1. نقل المؤهلات
                foreach (var examQual in examApp.Qualifications)
                {
                    var bachType = db.QualificationTypes.FirstOrDefault(t => t.Name.Contains("بكالوريوس") || t.Name.Contains("ليسانس"));
                    db.Qualifications.Add(new Qualification
                    {
                        GraduateApplicationId = graduateAppId,
                        QualificationTypeId = bachType != null ? bachType.Id : 1,
                        UniversityName = examQual.UniversityName,
                        GraduationYear = examQual.GraduationYear,
                        Faculty = "منقول من طلب الانتساب",
                        Specialization = "منقول"
                    });
                }

                // 2. نقل الشهادة الجامعية (أو المرفقات الأخرى)
                if (!string.IsNullOrEmpty(examApp.BachelorCertificatePath))
                {
                    var certType = db.AttachmentTypes.FirstOrDefault(t => t.Name.Contains("شهادة"));
                    db.Attachments.Add(new Attachment
                    {
                        GraduateApplicationId = graduateAppId,
                        AttachmentTypeId = certType != null ? certType.Id : 1,
                        FilePath = examApp.BachelorCertificatePath,
                        OriginalFileName = "Bachelor_From_Exam.pdf",
                        UploadDate = DateTime.Now
                    });
                }

                db.SaveChanges();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error Transferring Data: " + ex.Message);
            }
        }

        private string SaveFile(HttpPostedFileBase file, string subFolder)
        {
            var fileName = Path.GetFileName(file.FileName);
            var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(fileName)}";
            var directoryPath = Server.MapPath($"~/Uploads/{subFolder}");
            if (!Directory.Exists(directoryPath)) Directory.CreateDirectory(directoryPath);
            var fullPath = Path.Combine(directoryPath, uniqueFileName);
            file.SaveAs(fullPath);
            return $"/Uploads/{subFolder}/{uniqueFileName}";
        }

        private static List<SelectListItem> GetPalestinianGovernorates()
        {
            return new List<SelectListItem> {
                new SelectListItem { Text = "محافظة غزة", Value = "محافظة غزة" },
                new SelectListItem { Text = "محافظة خان يونس", Value = "محافظة خان يونس" },
                new SelectListItem { Text = "محافظة رفح", Value = "محافظة رفح" },
                new SelectListItem { Text = "محافظة شمال غزة", Value = "محافظة شمال غزة" },
                new SelectListItem { Text = "محافظة دير البلح", Value = "محافظة دير البلح" }
             };
        }

        private static List<SelectListItem> GetCountries()
        {
            return new List<SelectListItem> {
                new SelectListItem { Text = "دولة فلسطين", Value = "دولة فلسطين" },
                new SelectListItem { Text = "مصر", Value = "مصر" },
                new SelectListItem { Text = "الأردن", Value = "الأردن" }
             };
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UndoReject(int id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Decide"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var application = db.GraduateApplications.Find(id);
            if (application == null) return HttpNotFound();

            if (application.ApplicationStatus?.Name == "مرفوض")
            {
                var reviewStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "قيد المراجعة" || s.Name == "طلب جديد");
                if (reviewStatus != null)
                {
                    application.ApplicationStatusId = reviewStatus.Id;
                    application.Notes = "تم التراجع عن الرفض الإداري بتاريخ " + DateTime.Now.ToString("yyyy-MM-dd") + ". " + application.Notes;
                    db.SaveChanges();

                    AuditService.LogAction("Undo Reject", "GraduateApplications", $"Reverted rejection for {application.ArabicName}");
                    TempData["SuccessMessage"] = "تم التراجع عن الرفض وإعادة الملف لـ (قيد المراجعة) بنجاح.";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "لا يمكن إجراء التراجع إلا للطلبات المرفوضة.";
            }

            return RedirectToAction("Details", new { id = id });
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
        #endregion
    }
}