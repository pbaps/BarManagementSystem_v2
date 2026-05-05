using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using System.Collections.Generic;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.IO;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class OralExamCommitteeController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==================================================================
        // 1. العرض والبحث (Index)
        // ==================================================================
        public ActionResult Index(string filter = "Active")
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var query = db.OralExamCommittees
                          .Include(c => c.Members)
                          .Include(c => c.Enrollments);

            if (filter == "Active") { query = query.Where(c => c.IsActive); }
            else if (filter == "Inactive") { query = query.Where(c => !c.IsActive); }

            var committees = query.OrderByDescending(c => c.FormationDate).ToList();

            var viewModelList = committees.Select(c => new OralExamCommitteeViewModel
            {
                Id = c.Id,
                CommitteeName = c.CommitteeName,
                FormationDate = c.FormationDate,
                IsActive = c.IsActive,
                MemberCount = c.Members.Count,
                AssignedTraineesCount = c.Enrollments.Count
            }).ToList();

            ViewBag.Filter = filter;
            return View(viewModelList);
        }

        // ==================================================================
        // 2. تشكيل لجنة جديدة (Create)
        // ==================================================================
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var viewModel = new OralExamCommitteeViewModel();
            viewModel.AvailableMembers = GetAvailableMembers();

            // 💡 التعديل هنا
            ViewBag.AvailableMembers = GetAvailableMembers();
            ViewBag.AvailableRoles = new List<string> { "رئيس اللجنة", "عضو ممتحن" };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(OralExamCommitteeViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var memberIds = viewModel.Members?.Where(m => m.MemberLawyerId > 0).Select(m => m.MemberLawyerId).ToList() ?? new List<int>();

            if (memberIds.Count != memberIds.Distinct().Count())
                ModelState.AddModelError("Members", "لا يمكن اختيار نفس العضو أكثر من مرة.");

            if (viewModel.Members == null || !viewModel.Members.Any(m => m.Role == "رئيس اللجنة" && m.MemberLawyerId > 0))
                ModelState.AddModelError("Members", "يجب تحديد 'رئيس اللجنة'.");

            if (ModelState.IsValid)
            {
                var committee = new OralExamCommittee
                {
                    CommitteeName = viewModel.CommitteeName,
                    FormationDate = viewModel.FormationDate,
                    IsActive = viewModel.IsActive,
                    Members = new List<OralExamCommitteeMember>()
                };

                foreach (var memberVM in viewModel.Members.Where(m => m.MemberLawyerId > 0 && !string.IsNullOrEmpty(m.Role)))
                {
                    committee.Members.Add(new OralExamCommitteeMember
                    {
                        MemberLawyerId = memberVM.MemberLawyerId,
                        Role = memberVM.Role
                    });
                }

                if (committee.Members.Any())
                {
                    db.OralExamCommittees.Add(committee);
                    try
                    {
                        db.SaveChanges();
                        AuditService.LogAction("Create Oral Exam Committee", "OralExamCommittee", $"Created committee '{committee.CommitteeName}' with {committee.Members.Count} members.");
                        TempData["SuccessMessage"] = "تم إنشاء اللجنة الشفوية بنجاح.";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "حدث خطأ أثناء الحفظ: " + (ex.InnerException?.Message ?? ex.Message));
                    }
                }
                else
                {
                    ModelState.AddModelError("Members", "يجب اختيار عضو واحد على الأقل.");
                }
            }
            viewModel.AvailableMembers = GetAvailableMembers();
            return View(viewModel);
        }

        // ==================================================================
        // 3. تعديل اللجنة (Edit)
        // ==================================================================
        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.OralExamCommittees.Include(c => c.Members).FirstOrDefault(c => c.Id == id);
            if (committee == null) return HttpNotFound();

            if (committee.Enrollments.Any())
            {
                TempData["ErrorMessage"] = "لا يمكن تعديل لجنة تم تعيين متدربين لها.";
                return RedirectToAction("Index");
            }

            var viewModel = new OralExamCommitteeViewModel
            {
                Id = committee.Id,
                CommitteeName = committee.CommitteeName,
                FormationDate = committee.FormationDate,
                IsActive = committee.IsActive,
                AvailableMembers = GetAvailableMembers(),
                AvailableRoles = new List<string> { "رئيس اللجنة", "عضو ممتحن" },
                Members = committee.Members.Select(m => new CommitteeMemberSelection
                {
                    MemberLawyerId = m.MemberLawyerId,
                    Role = m.Role
                }).ToList()
            };

            // 💡 التعديل هنا
            ViewBag.AvailableMembers = GetAvailableMembers();
            ViewBag.AvailableRoles = new List<string> { "رئيس اللجنة", "عضو ممتحن" };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(OralExamCommitteeViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var memberIds = viewModel.Members?.Where(m => m.MemberLawyerId > 0).Select(m => m.MemberLawyerId).ToList() ?? new List<int>();
            if (memberIds.Count != memberIds.Distinct().Count()) ModelState.AddModelError("Members", "تكرار العضو.");

            if (ModelState.IsValid)
            {
                var committeeInDb = db.OralExamCommittees.Include(c => c.Members).FirstOrDefault(c => c.Id == viewModel.Id);
                if (committeeInDb == null) return HttpNotFound();

                if (db.OralExamEnrollments.Any(e => e.OralExamCommitteeId == viewModel.Id))
                {
                    TempData["ErrorMessage"] = "لا يمكن تعديل لجنة مرتبطة بمتدربين.";
                    return RedirectToAction("Index");
                }

                committeeInDb.CommitteeName = viewModel.CommitteeName;
                committeeInDb.FormationDate = viewModel.FormationDate;
                committeeInDb.IsActive = viewModel.IsActive;

                db.OralExamCommitteeMembers.RemoveRange(committeeInDb.Members);

                foreach (var memberVM in viewModel.Members.Where(m => m.MemberLawyerId > 0 && !string.IsNullOrEmpty(m.Role)))
                {
                    db.OralExamCommitteeMembers.Add(new OralExamCommitteeMember
                    {
                        OralExamCommitteeId = committeeInDb.Id,
                        MemberLawyerId = memberVM.MemberLawyerId,
                        Role = memberVM.Role
                    });
                }

                try
                {
                    db.SaveChanges();
                    AuditService.LogAction("Edit Oral Exam Committee", "OralExamCommittee", $"Updated committee ID {committeeInDb.Id}.");
                    TempData["SuccessMessage"] = "تم تعديل اللجنة بنجاح.";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "حدث خطأ: " + (ex.InnerException?.Message ?? ex.Message));
                }
            }
            viewModel.AvailableMembers = GetAvailableMembers();
            return View(viewModel);
        }

        // ==================================================================
        // 4. تفعيل/تعطيل (ToggleStatus)
        // ==================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleStatus(int id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var committee = db.OralExamCommittees.Find(id);
            if (committee == null) return HttpNotFound();

            if (committee.IsActive && db.OralExamEnrollments.Any(e => e.OralExamCommitteeId == id && e.Result == null))
            {
                TempData["ErrorMessage"] = "لا يمكن إلغاء تفعيل لجنة مرتبطة بمتدربين لم يمتحنوا بعد.";
                return RedirectToAction("Index");
            }

            committee.IsActive = !committee.IsActive;
            db.SaveChanges();

            AuditService.LogAction("Toggle Committee Status", "OralExamCommittee", $"Committee '{committee.CommitteeName}' status set to {committee.IsActive}.");
            TempData["SuccessMessage"] = $"تم {(committee.IsActive ? "تفعيل" : "إلغاء تفعيل")} اللجنة.";
            return RedirectToAction("Index");
        }

        // ==================================================================
        // 5. تفاصيل اللجنة وتعيين المتدربين (Details) - بالشرط المخصص
        // ==================================================================
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.OralExamCommittees
                .Include(c => c.Members.Select(m => m.MemberLawyer))
                .Include(c => c.Enrollments.Select(e => e.Trainee))
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            var enrolledTraineeIds = committee.Enrollments.Select(e => e.GraduateApplicationId).ToHashSet();

            // 💡 الشرط الخطير: يجب أن يكون قد نجح في التحريري ليظهر اسمه في قائمة الشفوي!
            var successfulWrittenExamTraineeIds = db.ExamEnrollments
                .Where(e => e.Exam.ExamType.Name.Contains("إنهاء تدريب") && e.Result == "ناجح")
                .Select(e => e.GraduateApplicationId).Where(i => i.HasValue).Select(i => i.Value)
                .Distinct().ToHashSet();

            var availableTrainees = db.GraduateApplications
                .Where(ga => ga.ApplicationStatus.Name == "متدرب مقيد" &&
                             successfulWrittenExamTraineeIds.Contains(ga.Id) &&
                             !enrolledTraineeIds.Contains(ga.Id))
                .Select(ga => new SelectListItem
                {
                    Value = ga.Id.ToString(),
                    Text = ga.ArabicName + " (رقم: " + ga.TraineeSerialNo + ")"
                }).ToList();

            var viewModel = new OralExamDetailsViewModel
            {
                CommitteeId = committee.Id,
                CommitteeName = committee.CommitteeName,
                IsActive = committee.IsActive,
                FormationDate = committee.FormationDate,
                Members = committee.Members.ToList(),
                EnrolledTrainees = committee.Enrollments.ToList(),
                AvailableTrainees = availableTrainees
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignTrainees(OralExamDetailsViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (viewModel.SelectedTraineeIds != null && viewModel.SelectedTraineeIds.Any())
            {
                int count = 0;
                foreach (var traineeId in viewModel.SelectedTraineeIds)
                {
                    bool alreadyEnrolled = db.OralExamEnrollments.Any(e => e.GraduateApplicationId == traineeId && e.OralExamCommitteeId == viewModel.CommitteeId);
                    if (!alreadyEnrolled)
                    {
                        db.OralExamEnrollments.Add(new OralExamEnrollment
                        {
                            GraduateApplicationId = traineeId,
                            OralExamCommitteeId = viewModel.CommitteeId,
                            ExamDate = viewModel.ExamDate,
                            Result = "قيد الانتظار"
                        });
                        count++;
                    }
                }
                db.SaveChanges();
                AuditService.LogAction("Assign Trainees to Oral Exam", "OralExamCommittee", $"Assigned {count} trainees to committee ID {viewModel.CommitteeId}.");
                TempData["SuccessMessage"] = "تم تسجيل المتدربين المختارين في اللجنة بنجاح.";
            }
            else
            {
                TempData["InfoMessage"] = "لم يتم اختيار أي متدربين جدد.";
            }
            return RedirectToAction("Details", new { id = viewModel.CommitteeId });
        }

        // ==================================================================
        // 6. رصد النتائج (Record Result)
        // ==================================================================
        public ActionResult RecordResult(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var enrollment = db.OralExamEnrollments
                .Include(e => e.Trainee)
                .Include(e => e.OralExamCommittee)
                .FirstOrDefault(e => e.Id == id);

            if (enrollment == null) return HttpNotFound();

            if (enrollment.Result != "قيد الانتظار")
            {
                TempData["InfoMessage"] = "تم تسجيل نتيجة هذا الاختبار مسبقاً.";
            }

            var viewModel = new RecordOralExamResultViewModel
            {
                EnrollmentId = enrollment.Id,
                TraineeName = enrollment.Trainee.ArabicName,
                CommitteeName = enrollment.OralExamCommittee.CommitteeName,
                ExamDate = enrollment.ExamDate,
                Result = enrollment.Result,
                CommitteeId = enrollment.OralExamCommitteeId
            };

            ViewBag.ResultsList = new SelectList(new[] { "ناجح", "راسب", "لم يحضر" });
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RecordResult(RecordOralExamResultViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (!ModelState.IsValid)
            {
                ViewBag.ResultsList = new SelectList(new[] { "ناجح", "راسب", "لم يحضر" }, viewModel.Result);
                return View(viewModel);
            }

            var enrollment = db.OralExamEnrollments
                .Include(e => e.Trainee)
                .FirstOrDefault(e => e.Id == viewModel.EnrollmentId);

            if (enrollment == null) return HttpNotFound();

            // 💡 التعديل هنا: تحويل صريح لـ double? لحل الخطأ CS0266
            enrollment.Result = viewModel.Result;
            enrollment.Score = (double?)viewModel.Score;
            enrollment.Notes = viewModel.Notes;

            try
            {
                db.SaveChanges();
                AuditService.LogAction("Record Oral Exam Result", "OralExamCommittee", $"Result '{viewModel.Result}' recorded for Trainee {enrollment.Trainee?.ArabicName}.");
                TempData["SuccessMessage"] = $"تم رصد النتيجة ({viewModel.Result}) بنجاح.";

                if (viewModel.Result == "ناجح")
                {
                    TempData["InfoMessage"] = "أصبح المتدرب الآن مؤهلاً للتقدم بطلب أداء اليمين (إذا استوفى باقي الشروط).";
                }

                return RedirectToAction("Details", new { id = enrollment.OralExamCommitteeId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "حدث خطأ أثناء الحفظ: " + ex.Message);
                ViewBag.ResultsList = new SelectList(new[] { "ناجح", "راسب", "لم يحضر" }, viewModel.Result);
                return View(viewModel);
            }
        }

        // ============================================================
        // 7. نماذج الطباعة والتقارير
        // ============================================================
        public ActionResult PrintMasterSheet(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.OralExamCommittees
                .Include(c => c.Members.Select(m => m.MemberLawyer))
                .Include(c => c.Enrollments.Select(e => e.Trainee))
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            AuditService.LogAction("Print Master Sheet", "OralExamCommittee", $"Printed master sheet for committee {committee.CommitteeName}");
            return View("PrintMasterSheet", committee);
        }

        public ActionResult PrintMemberScoreSheets(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.OralExamCommittees
                .Include(c => c.Members.Select(m => m.MemberLawyer))
                .Include(c => c.Enrollments.Select(e => e.Trainee))
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            AuditService.LogAction("Print Member Sheets", "OralExamCommittee", $"Printed member score sheets for committee {committee.CommitteeName}");
            return View("PrintMemberScoreSheets", committee);
        }

        // ============================================================
        // 8. دوال مساعدة (Helpers)
        // ============================================================
        [HttpGet]
        public ActionResult GetNewMemberRow(int index)
        {
            ViewBag.Index = index;
            ViewBag.AvailableMembers = GetAvailableMembers();
            ViewBag.AvailableRoles = new List<string> { "رئيس اللجنة", "عضو ممتحن" };
            var model = new CommitteeMemberSelection();
            return PartialView("_CommitteeMemberEditorRow", model);
        }

        private SelectList GetAvailableMembers()
        {
            var practicingStatusId = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول")?.Id ?? 0;
            if (practicingStatusId > 0)
            {
                var members = db.GraduateApplications
                              .Where(ga => ga.ApplicationStatusId == practicingStatusId)
                              .OrderBy(ga => ga.ArabicName)
                              .Select(ga => new { Id = ga.Id, Name = ga.ArabicName + " (رقم: " + ga.Id + ")" })
                              .ToList();
                return new SelectList(members, "Id", "Name");
            }
            return new SelectList(Enumerable.Empty<SelectListItem>());
        }
        // ============================================================
        // 8. تصدير نتائج الشفوي إلى إكسل
        // ============================================================
        [HttpGet]
        public ActionResult ExportResultsToExcel(int? id)
        {
            if (!PermissionHelper.HasPermission("CanExport") && !PermissionHelper.HasPermission("Exams_Manage"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.OralExamCommittees
                .Include(c => c.Enrollments.Select(e => e.Trainee))
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("نتائج الشفوي");
                ws.View.RightToLeft = true; // دعم اللغة العربية

                // الترويسة
                ws.Cells["A1"].Value = "م";
                ws.Cells["B1"].Value = "رقم القيد";
                ws.Cells["C1"].Value = "اسم المتدرب الرباعي";
                ws.Cells["D1"].Value = "تاريخ الامتحان";
                ws.Cells["E1"].Value = "الدرجة";
                ws.Cells["F1"].Value = "النتيجة النهائية";
                ws.Cells["G1"].Value = "ملاحظات";

                using (var range = ws.Cells["A1:G1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.DarkBlue);
                    range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                int row = 2;
                int counter = 1;
                foreach (var en in committee.Enrollments.OrderBy(e => e.Trainee.ArabicName))
                {
                    ws.Cells[row, 1].Value = counter++;
                    ws.Cells[row, 2].Value = en.Trainee.TraineeSerialNo;
                    ws.Cells[row, 3].Value = en.Trainee.ArabicName;
                    ws.Cells[row, 4].Value = en.ExamDate.ToString("yyyy-MM-dd");

                    ws.Cells[row, 5].Value = en.Score.HasValue ? en.Score.ToString() : "-";
                    ws.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6].Value = en.Result ?? "بانتظار الرصد";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 6].Style.Font.Bold = true;

                    ws.Cells[row, 7].Value = en.Notes;

                    // تلوين النتيجة
                    if (en.Result == "ناجح") ws.Cells[row, 6].Style.Font.Color.SetColor(System.Drawing.Color.Green);
                    else if (en.Result == "راسب" || en.Result == "لم يحضر") ws.Cells[row, 6].Style.Font.Color.SetColor(System.Drawing.Color.Red);

                    row++;
                }

                ws.Cells.AutoFitColumns();
                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                string fileName = $"نتائج_الشفوي_{committee.CommitteeName}_{DateTime.Now:yyyyMMdd}.xlsx";
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}