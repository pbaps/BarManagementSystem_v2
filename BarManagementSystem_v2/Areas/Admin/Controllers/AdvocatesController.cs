using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.ViewModels;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class AdvocatesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ============================================================
        // 1. عرض سجل الأساتذة المحامين (Index)
        // ============================================================
        public ActionResult Index(string searchTerm, int? statusId)
        {
            if (!PermissionHelper.HasPermission("Advocates_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var advocateStatuses = new[] { "محامي مزاول", "محامي غير مزاول", "محامي متقاعد", "موظف", "مشطوب", "محامي متوفي" };

            var query = db.GraduateApplications.AsNoTracking()
                .Include(a => a.ApplicationStatus)
                .Include(a => a.ContactInfo)
                .Where(a => a.ApplicationStatus != null && advocateStatuses.Contains(a.ApplicationStatus.Name));

            if (statusId.HasValue && statusId.Value > 0)
            {
                query = query.Where(a => a.ApplicationStatusId == statusId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = searchTerm.Trim();
                query = query.Where(a => a.ArabicName.Contains(term) ||
                                         a.NationalIdNumber.Contains(term) ||
                                         a.MembershipId == term); // 💡 الاعتماد على MembershipId في البحث
            }

            var advocates = query.OrderBy(a => a.ArabicName).ToList();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.StatusId = statusId;

            var availableStatuses = db.ApplicationStatuses.Where(s => advocateStatuses.Contains(s.Name)).ToList();
            ViewBag.Statuses = new SelectList(availableStatuses, "Id", "Name", statusId);

            return View(advocates);
        }

        // ============================================================
        // 2. طباعة شهادة المزاولة (عربي)
        // ============================================================
        [HttpGet]
        public ActionResult PrintCertificateAr(int id, int boardMemberId)
        {
            var advocate = db.GraduateApplications
                .Include(a => a.ApplicationStatus)
                .FirstOrDefault(a => a.Id == id && a.ApplicationStatus.Name == "محامي مزاول");

            if (advocate == null) return HttpNotFound();

            var oathInfo = db.OathRequests
                .Include(r => r.OathCeremony)
                .Where(r => r.GraduateApplicationId == id && r.Status == "مكتمل")
                .OrderByDescending(r => r.Id)
                .FirstOrDefault();

            var boardMember = db.BoardMembers.Find(boardMemberId);

            var viewModel = new AdvocateCertificateViewModel
            {
                ArabicName = advocate.ArabicName,
                EnglishName = advocate.EnglishName,
                NationalId = advocate.NationalIdNumber,
                MembershipNo = advocate.MembershipId, // 💡 تم التحديث
                BirthDate = advocate.BirthDate,
                PracticeStartDate = advocate.PracticeStartDate ?? advocate.SubmissionDate,
                SessionNo = oathInfo?.OathCeremonyId.ToString() ?? "---",
                SessionDate = oathInfo?.OathCeremony?.CeremonyDate ?? DateTime.Now,
                SignatoryName = boardMember?.Name ?? "صافي محمود الدحدوح",
                SignatoryTitle = boardMember?.Title ?? "نائب نقيب المحامين"
            };

            return View("PrintAdvocateCertificateAr", viewModel);
        }

        // ============================================================
        // 3. طباعة شهادة المزاولة (إنجليزي)
        // ============================================================
        [HttpGet]
        public ActionResult PrintCertificateEn(int id, int boardMemberId)
        {
            var advocate = db.GraduateApplications.Find(id);
            if (advocate == null) return HttpNotFound();

            var oathInfo = db.OathRequests.Include(r => r.OathCeremony)
                .FirstOrDefault(r => r.GraduateApplicationId == id && r.Status == "مكتمل");

            var boardMember = db.BoardMembers.Find(boardMemberId);

            var viewModel = new AdvocateCertificateViewModel
            {
                ArabicName = advocate.ArabicName,
                EnglishName = advocate.EnglishName,
                NationalId = advocate.NationalIdNumber,
                MembershipNo = advocate.MembershipId, // 💡 تم التحديث
                BirthDate = advocate.BirthDate,
                PracticeStartDate = advocate.PracticeStartDate ?? DateTime.Now,
                SessionNo = oathInfo?.OathCeremonyId.ToString() ?? "---",
                SessionDate = oathInfo?.OathCeremony?.CeremonyDate ?? DateTime.Now,
                SignatoryName = boardMember?.Name,
                SignatoryTitle = boardMember?.Title
            };

            return View("PrintAdvocateCertificateEn", viewModel);
        }

        // ============================================================
        // 4. طباعة بطاقة المحامي المزاول
        // ============================================================
        [HttpGet]
        public ActionResult PrintAdvocateIDCard(int id, int boardMemberId)
        {
            var advocate = db.GraduateApplications
                .Include(t => t.Qualifications)
                .FirstOrDefault(t => t.Id == id);

            if (advocate == null) return HttpNotFound();

            var boardMember = db.BoardMembers.Find(boardMemberId);
            int currentYear = DateTime.Now.Year;

            var viewModel = new TraineeIDCardViewModel
            {
                TraineeName = advocate.ArabicName,
                NationalId = advocate.MembershipId ?? advocate.NationalIdNumber, // 💡 إعطاء الأولوية لرقم العضوية على الهوية
                SupervisorName = "---",
                University = advocate.Qualifications?.FirstOrDefault()?.UniversityName ?? "---",
                Governorate = advocate.OfficeCity ?? "غزة",
                TrainingStartDate = advocate.PracticeStartDate,
                ValidUntil = new DateTime(currentYear, 12, 31),
                PersonalPhotoPath = advocate.PersonalPhotoPath,
                BoardMemberName = boardMember?.Name ?? "صافي الدحدوح",
                BoardMemberTitle = boardMember?.Title ?? "نائب نقيب المحامين",
                CurrentYear = currentYear
            };

            return View("PrintAdvocateIDCard", viewModel);
        }

        // ============================================================
        // 5. عرض الملف الشامل للمحامي (Details)
        // ============================================================
        [HttpGet]
        public ActionResult Details(int id)
        {
            if (!PermissionHelper.HasPermission("Advocates_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var advocateStatuses = new[] { "محامي مزاول", "محامي غير مزاول", "محامي متقاعد", "موظف", "مشطوب", "محامي متوفي" };

            var advocate = db.GraduateApplications
                .Include(a => a.ApplicationStatus)
                .Include(a => a.ContactInfo)
                .Include(a => a.Qualifications)
                .FirstOrDefault(a => a.Id == id && a.ApplicationStatus != null && advocateStatuses.Contains(a.ApplicationStatus.Name));

            if (advocate == null) return HttpNotFound();

            var oathHistory = db.OathRequests
                .Include(r => r.OathCeremony)
                .Where(r => r.GraduateApplicationId == id && r.Status == "مكتمل")
                .OrderByDescending(r => r.Id)
                .ToList();

            ViewBag.BoardMembers = db.BoardMembers
                .Where(b => b.IsActive && (b.Title.Contains("نقيب") || b.Title.Contains("نائب نقيب")))
                .ToList();

            var viewModel = new AdvocateDetailsViewModel
            {
                Advocate = advocate,
                OathHistory = oathHistory
            };

            ViewBag.Title = "ملف الأستاذ: " + advocate.ArabicName;
            return View(viewModel);
        }

        // ============================================================
        // 6. تعديل بيانات المحامي (GET)
        // ============================================================
        [HttpGet]
        public ActionResult Edit(int id)
        {
            if (!PermissionHelper.HasPermission("Advocates_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var advocateStatuses = new[] { "محامي مزاول", "محامي غير مزاول", "محامي متقاعد", "موظف", "مشطوب", "محامي متوفي" };

            var advocate = db.GraduateApplications
                .Include(a => a.ContactInfo)
                .Include(a => a.ApplicationStatus)
                .FirstOrDefault(a => a.Id == id && a.ApplicationStatus != null && advocateStatuses.Contains(a.ApplicationStatus.Name));

            if (advocate == null) return HttpNotFound();

            var viewModel = new BarManagementSystem_v2.ViewModels.GraduateApplicationViewModel
            {
                Id = advocate.Id,
                ArabicName = advocate.ArabicName,
                EnglishName = advocate.EnglishName,
                NationalIdNumber = advocate.NationalIdNumber,
                NationalIdTypeId = advocate.NationalIdTypeId,
                Nationality = advocate.Nationality,
                BirthDate = advocate.BirthDate,
                BirthPlace = advocate.BirthPlace,
                GenderId = advocate.GenderId,
                TraineeSerialNo = advocate.TraineeSerialNo,
                MembershipId = advocate.MembershipId, // 💡 إضافة الحقل الجديد
                TrainingStartDate = advocate.TrainingStartDate,
                TrainingEndDate = advocate.TrainingEndDate,
                PracticeStartDate = advocate.PracticeStartDate,
                ApplicationStatusId = advocate.ApplicationStatusId,
                OfficeName = advocate.OfficeName,
                OfficeCity = advocate.OfficeCity,
                OfficeStreet = advocate.OfficeStreet,
                OfficePhone = advocate.OfficePhone,
                OfficeMobile = advocate.OfficeMobile,
                BankName = advocate.BankName,
                BankBranch = advocate.BankBranch,
                AccountNumber = advocate.AccountNumber,
                Iban = advocate.Iban,
                DeathDate = advocate.DeathDate,
                DeathNotes = advocate.DeathNotes,

                ContactInfo = new ContactInfo
                {
                    Governorate = advocate.ContactInfo?.Governorate,
                    City = advocate.ContactInfo?.City,
                    Street = advocate.ContactInfo?.Street,
                    MobileNumber = advocate.ContactInfo?.MobileNumber,
                    Email = advocate.ContactInfo?.Email
                }
            };

            PopulateDropdowns(viewModel);
            return View(viewModel);
        }

        // ============================================================
        // 7. حفظ تعديلات المحامي والأتمتة الإدارية (POST)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(BarManagementSystem_v2.ViewModels.GraduateApplicationViewModel model)
        {
            if (!PermissionHelper.HasPermission("Advocates_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                var advocateToUpdate = db.GraduateApplications
                    .Include(a => a.ContactInfo)
                    .FirstOrDefault(a => a.Id == model.Id);

                if (advocateToUpdate == null) return HttpNotFound();

                advocateToUpdate.ArabicName = model.ArabicName;
                advocateToUpdate.EnglishName = model.EnglishName;
                advocateToUpdate.NationalIdNumber = model.NationalIdNumber;
                advocateToUpdate.NationalIdTypeId = model.NationalIdTypeId;
                advocateToUpdate.Nationality = model.Nationality;
                advocateToUpdate.BirthDate = model.BirthDate;
                advocateToUpdate.BirthPlace = model.BirthPlace;
                advocateToUpdate.GenderId = model.GenderId;

                advocateToUpdate.TraineeSerialNo = model.TraineeSerialNo;
                advocateToUpdate.MembershipId = model.MembershipId; // 💡 حفظ الحقل الجديد
                advocateToUpdate.TrainingStartDate = model.TrainingStartDate;
                advocateToUpdate.TrainingEndDate = model.TrainingEndDate;
                advocateToUpdate.PracticeStartDate = model.PracticeStartDate;
                advocateToUpdate.ApplicationStatusId = model.ApplicationStatusId;

                advocateToUpdate.OfficeName = model.OfficeName;
                advocateToUpdate.OfficeCity = model.OfficeCity;
                advocateToUpdate.OfficeStreet = model.OfficeStreet;
                advocateToUpdate.OfficePhone = model.OfficePhone;
                advocateToUpdate.OfficeMobile = model.OfficeMobile;

                advocateToUpdate.BankName = model.BankName;
                advocateToUpdate.BankBranch = model.BankBranch;
                advocateToUpdate.AccountNumber = model.AccountNumber;
                advocateToUpdate.Iban = model.Iban;

                if (advocateToUpdate.ContactInfo == null)
                    advocateToUpdate.ContactInfo = new ContactInfo();

                advocateToUpdate.ContactInfo.Governorate = model.ContactInfo.Governorate;
                advocateToUpdate.ContactInfo.City = model.ContactInfo.City;
                advocateToUpdate.ContactInfo.Street = model.ContactInfo.Street;
                advocateToUpdate.ContactInfo.MobileNumber = model.ContactInfo.MobileNumber;
                advocateToUpdate.ContactInfo.Email = model.ContactInfo.Email;

                var deceasedStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي متوفي");

                if (deceasedStatus != null && model.ApplicationStatusId == deceasedStatus.Id)
                {
                    advocateToUpdate.DeathDate = model.DeathDate ?? DateTime.Now;
                    advocateToUpdate.DeathNotes = model.DeathNotes;
                    advocateToUpdate.StopFutureBilling = true;

                    if (advocateToUpdate.UserId.HasValue)
                    {
                        var portalAccount = db.Users.Find(advocateToUpdate.UserId.Value);
                        if (portalAccount != null) portalAccount.IsActive = false;
                    }

                    var pendingVouchers = db.PaymentVouchers
                        .Where(v => v.GraduateApplicationId == advocateToUpdate.Id && v.Status == "غير مسدد")
                        .ToList();

                    foreach (var voucher in pendingVouchers)
                    {
                        voucher.Status = "ملغاة - حالة وفاة";
                        voucher.Notes = "تم الإلغاء آلياً بسبب وفاة المحامي بتاريخ " + DateTime.Now.ToString("yyyy/MM/dd");
                    }
                }
                else
                {
                    advocateToUpdate.DeathDate = null;
                    advocateToUpdate.DeathNotes = null;
                    advocateToUpdate.StopFutureBilling = false;
                }

                if (model.PersonalPhotoFile != null && model.PersonalPhotoFile.ContentLength > 0)
                {
                    string fileName = System.IO.Path.GetFileName(model.PersonalPhotoFile.FileName);
                    string extension = System.IO.Path.GetExtension(fileName);
                    string newFileName = $"Advocate_{model.Id}_{DateTime.Now.Ticks}{extension}";
                    string path = System.IO.Path.Combine(Server.MapPath("~/Uploads/PersonalPhotos/"), newFileName);

                    if (!System.IO.Directory.Exists(Server.MapPath("~/Uploads/PersonalPhotos/")))
                        System.IO.Directory.CreateDirectory(Server.MapPath("~/Uploads/PersonalPhotos/"));

                    model.PersonalPhotoFile.SaveAs(path);
                    advocateToUpdate.PersonalPhotoPath = $"/Uploads/PersonalPhotos/{newFileName}";
                }

                db.Entry(advocateToUpdate).State = EntityState.Modified;
                db.SaveChanges();

                TempData["SuccessMessage"] = "تم تحديث بيانات المحامي وتطبيق الإجراءات الإدارية بنجاح.";
                return RedirectToAction("Details", new { id = model.Id });
            }

            PopulateDropdowns(model);
            return View(model);
        }

        private void PopulateDropdowns(BarManagementSystem_v2.ViewModels.GraduateApplicationViewModel model)
        {
            model.NationalIdTypes = new SelectList(db.NationalIdTypes, "Id", "Name", model.NationalIdTypeId);
            model.Genders = new SelectList(db.Genders, "Id", "Name", model.GenderId);
            model.ApplicationStatuses = new SelectList(db.ApplicationStatuses, "Id", "Name", model.ApplicationStatusId);
            model.Countries = new SelectList(new[] { "فلسطين", "الأردن", "مصر", "سوريا", "أخرى" });
            model.Governorates = new SelectList(new[] { "غزة", "شمال غزة", "الوسطى", "خانيونس", "رفح", "القدس", "رام الله", "نابلس", "الخليل", "جنين", "بيت لحم", "طولكرم", "قلقيلية", "أريحا", "سلفيت", "طوباس" });
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}