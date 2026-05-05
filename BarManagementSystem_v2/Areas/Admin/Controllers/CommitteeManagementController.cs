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
    [Authorize] // 💡 نستخدم الأوثرايز القياسي هنا
    public class CommitteeManagementController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index(string filter = "Active")
        {
            // 💡 الحارس الأمني الجديد
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var query = db.DiscussionCommittees.Include(c => c.Members).Include(c => c.Researches);
            if (filter == "Active") query = query.Where(c => c.IsActive);
            else if (filter == "Inactive") query = query.Where(c => !c.IsActive);

            var committees = query.OrderByDescending(c => c.FormationDate).ToList();
            var viewModelList = committees.Select(c => new CommitteeViewModel
            {
                Id = c.Id,
                CommitteeName = c.CommitteeName,
                FormationDate = c.FormationDate,
                IsActive = c.IsActive,
                MemberCount = c.Members.Count,
                AssignedResearchesCount = c.Researches.Count
            }).ToList();

            ViewBag.Filter = filter;
            return View(viewModelList);
        }

        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var viewModel = new CommitteeViewModel
            {
                Members = new List<CommitteeMemberSelection>
                {
                     new CommitteeMemberSelection { Role = "رئيس اللجنة" },
                     new CommitteeMemberSelection { Role = "عضو مناقش" },
                     new CommitteeMemberSelection { Role = "مشرف البحث" }
                }
            };

            ViewBag.AvailableMembers = GetAvailableMembers();
            ViewBag.AvailableRoles = new List<string> { "رئيس اللجنة", "عضو مناقش", "مشرف البحث", "عضو إضافي" };

            viewModel.AvailableMembers = GetAvailableMembers();
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CommitteeViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var validMembers = viewModel.Members?.Where(m => m.MemberLawyerId > 0 && !string.IsNullOrEmpty(m.Role)).ToList();

            if (validMembers == null || !validMembers.Any()) ModelState.AddModelError("Members", "يجب اختيار عضو واحد على الأقل.");
            else
            {
                if (!validMembers.Any(m => m.Role == "رئيس اللجنة")) ModelState.AddModelError("Members", "يجب تعيين 'رئيس اللجنة'.");
                if (validMembers.GroupBy(x => x.MemberLawyerId).Any(g => g.Count() > 1)) ModelState.AddModelError("Members", "لا يمكن تكرار نفس العضو في اللجنة.");
            }

            if (ModelState.IsValid)
            {
                var committee = new DiscussionCommittee
                {
                    CommitteeName = viewModel.CommitteeName,
                    FormationDate = viewModel.FormationDate,
                    IsActive = viewModel.IsActive,
                    Members = new List<CommitteeMember>()
                };

                foreach (var memberVM in validMembers)
                {
                    committee.Members.Add(new CommitteeMember { MemberLawyerId = memberVM.MemberLawyerId, Role = memberVM.Role });
                }

                db.DiscussionCommittees.Add(committee);
                db.SaveChanges();
                AuditService.LogAction("Create Committee", "CommitteeManagement", $"Created committee '{committee.CommitteeName}'");
                TempData["SuccessMessage"] = "تم تشكيل اللجنة بنجاح.";
                return RedirectToAction("Details", new { id = committee.Id });
            }

            ViewBag.AvailableMembers = GetAvailableMembers();
            ViewBag.AvailableRoles = new List<string> { "رئيس اللجنة", "عضو مناقش", "مشرف البحث", "عضو إضافي" };
            viewModel.AvailableMembers = GetAvailableMembers();
            return View(viewModel);
        }

        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.DiscussionCommittees.Include(c => c.Members).FirstOrDefault(c => c.Id == id);
            if (committee == null) return HttpNotFound();

            var viewModel = new CommitteeViewModel
            {
                Id = committee.Id,
                CommitteeName = committee.CommitteeName,
                FormationDate = committee.FormationDate,
                IsActive = committee.IsActive,
                AvailableMembers = GetAvailableMembers(),
                Members = committee.Members.Select(m => new CommitteeMemberSelection
                {
                    MemberLawyerId = m.MemberLawyerId,
                    Role = m.Role
                }).ToList()
            };

            ViewBag.AvailableMembers = GetAvailableMembers();
            ViewBag.AvailableRoles = new List<string> { "رئيس اللجنة", "عضو مناقش", "مشرف البحث", "عضو إضافي" };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(CommitteeViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var validMembers = viewModel.Members?.Where(m => m.MemberLawyerId > 0 && !string.IsNullOrEmpty(m.Role)).ToList();
            if (validMembers != null && validMembers.GroupBy(x => x.MemberLawyerId).Any(g => g.Count() > 1)) ModelState.AddModelError("Members", "لا يمكن تكرار نفس العضو.");
            if (validMembers != null && !validMembers.Any(m => m.Role == "رئيس اللجنة")) ModelState.AddModelError("Members", "يجب تعيين 'رئيس اللجنة'.");

            if (ModelState.IsValid)
            {
                var committeeInDb = db.DiscussionCommittees.Include(c => c.Members).FirstOrDefault(c => c.Id == viewModel.Id);
                if (committeeInDb == null) return HttpNotFound();

                committeeInDb.CommitteeName = viewModel.CommitteeName;
                committeeInDb.FormationDate = viewModel.FormationDate;
                committeeInDb.IsActive = viewModel.IsActive;

                db.CommitteeMembers.RemoveRange(committeeInDb.Members);
                foreach (var memberVM in validMembers)
                {
                    db.CommitteeMembers.Add(new CommitteeMember { DiscussionCommitteeId = committeeInDb.Id, MemberLawyerId = memberVM.MemberLawyerId, Role = memberVM.Role });
                }

                db.SaveChanges();
                AuditService.LogAction("Edit Committee", "CommitteeManagement", $"Updated committee ID {committeeInDb.Id}");
                TempData["SuccessMessage"] = "تم تحديث بيانات اللجنة بنجاح.";
                return RedirectToAction("Index");
            }

            ViewBag.AvailableMembers = GetAvailableMembers();
            ViewBag.AvailableRoles = new List<string> { "رئيس اللجنة", "عضو مناقش", "مشرف البحث", "عضو إضافي" };
            viewModel.AvailableMembers = GetAvailableMembers();
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleStatus(int id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var committee = db.DiscussionCommittees.Find(id);
            if (committee == null) return HttpNotFound();

            if (committee.IsActive && db.LegalResearches.Any(r => r.DiscussionCommitteeId == id && r.Status != "مكتمل" && r.Status != "مقبول"))
            {
                TempData["ErrorMessage"] = "لا يمكن إلغاء تفعيل لجنة مرتبطة بأبحاث قيد المعالجة.";
                return RedirectToAction("Index");
            }

            committee.IsActive = !committee.IsActive;
            db.SaveChanges();
            AuditService.LogAction("Toggle Status", "CommitteeManagement", $"Changed status of committee ID {id} to {committee.IsActive}");
            TempData["SuccessMessage"] = $"تم {(committee.IsActive ? "تفعيل" : "إلغاء تفعيل")} اللجنة بنجاح.";
            return RedirectToAction("Index");
        }

        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.DiscussionCommittees
                .Include(c => c.Members.Select(m => m.MemberLawyer))
                .Include(c => c.Researches.Select(r => r.Trainee))
                .FirstOrDefault(c => c.Id == id);
            if (committee == null) return HttpNotFound();

            var availableResearches = db.LegalResearches.Include(r => r.Trainee)
                .Where(r => r.Status == "مُقدم" && r.DiscussionCommitteeId == null)
                .ToList()
                .Select(r => new SelectListItem { Value = r.Id.ToString(), Text = $"بحث: {r.Title} - (المتدرب: {r.Trainee?.ArabicName})" })
                .ToList();

            var viewModel = new CommitteeDetailsViewModel
            {
                CommitteeId = committee.Id,
                CommitteeName = committee.CommitteeName,
                FormationDate = committee.FormationDate,
                IsActive = committee.IsActive,
                Members = committee.Members.ToList(),
                AssignedResearches = committee.Researches.ToList(),
                AvailableResearches = availableResearches
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignResearches(CommitteeDetailsViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (viewModel.SelectedResearchIds != null && viewModel.SelectedResearchIds.Any())
            {
                int count = 0;
                foreach (var researchId in viewModel.SelectedResearchIds)
                {
                    var research = db.LegalResearches.Find(researchId);
                    if (research != null && research.DiscussionCommitteeId == null)
                    {
                        research.DiscussionCommitteeId = viewModel.CommitteeId;
                        research.Status = "تم تعيين لجنة";
                        count++;
                    }
                }
                db.SaveChanges();
                AuditService.LogAction("Assign Researches", "CommitteeManagement", $"Assigned {count} researches to Committee ID {viewModel.CommitteeId}.");
                TempData["SuccessMessage"] = $"تم إضافة {count} أبحاث للجنة بنجاح.";
            }
            else TempData["InfoMessage"] = "لم يتم اختيار أي أبحاث.";

            return RedirectToAction("Details", new { id = viewModel.CommitteeId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveResearch(int researchId)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");

            var research = db.LegalResearches.Find(researchId);
            if (research == null) return HttpNotFound();
            int committeeId = research.DiscussionCommitteeId ?? 0;

            if (research.Status == "تم تعيين لجنة")
            {
                research.DiscussionCommitteeId = null;
                research.Status = "مُقدم";
                db.SaveChanges();
                AuditService.LogAction("Remove Research", "CommitteeManagement", $"Removed Research ID {researchId} from Committee.");
                TempData["SuccessMessage"] = "تم إزالة البحث من اللجنة وإعادته لقائمة الانتظار.";
            }
            else TempData["ErrorMessage"] = "لا يمكن إزالة بحث تم اتخاذ قرار بشأنه.";

            return RedirectToAction("Details", new { id = committeeId });
        }

        // === Helpers ===
        [HttpGet]
        public ActionResult GetNewMemberRow(int index)
        {
            ViewBag.Index = index;
            ViewBag.AvailableMembers = GetAvailableMembers();
            ViewBag.AvailableRoles = new List<string> { "رئيس اللجنة", "عضو مناقش", "مشرف البحث", "عضو إضافي" };
            return PartialView("_CommitteeMemberEditorRow", new CommitteeMemberSelection());
        }

        private SelectList GetAvailableMembers()
        {
            var practicingStatusId = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول")?.Id ?? 0;
            if (practicingStatusId > 0)
            {
                var members = db.GraduateApplications.Where(ga => ga.ApplicationStatusId == practicingStatusId).OrderBy(ga => ga.ArabicName)
                              .Select(ga => new { Id = ga.Id, Name = ga.ArabicName + " (" + ga.Id + ")" }).ToList();
                return new SelectList(members, "Id", "Name");
            }
            return new SelectList(Enumerable.Empty<SelectListItem>());
        }

        // === Printing ===
        public ActionResult PrintCommitteeAgenda(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.DiscussionCommittees.Include(c => c.Members.Select(m => m.MemberLawyer)).Include(c => c.Researches.Select(r => r.Trainee)).FirstOrDefault(c => c.Id == id);
            if (committee == null) return HttpNotFound();

            return View("PrintCommitteeAgenda", committee);
        }

        public ActionResult PrintEvaluationSheets(int? id)
        {
            if (!PermissionHelper.HasPermission("Exams_Manage")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.DiscussionCommittees.Include(c => c.Members.Select(m => m.MemberLawyer)).Include(c => c.Researches.Select(r => r.Trainee)).FirstOrDefault(c => c.Id == id);
            if (committee == null) return HttpNotFound();

            return View("PrintEvaluationSheets", committee);
        }
        // ==================================================================
        // 8. تصدير نتائج مناقشة الأبحاث إلى إكسل
        // ==================================================================
        [HttpGet]
        public ActionResult ExportResearchResultsToExcel(int? id)
        {
            if (!PermissionHelper.HasPermission("CanExport") && !PermissionHelper.HasPermission("Exams_Manage"))
                return RedirectToAction("AccessDenied", "AdminLogin");

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.DiscussionCommittees
                .Include(c => c.Researches.Select(r => r.Trainee))
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            using (var package = new ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("نتائج الأبحاث");
                ws.View.RightToLeft = true;

                ws.Cells["A1"].Value = "م";
                ws.Cells["B1"].Value = "رقم القيد";
                ws.Cells["C1"].Value = "اسم الباحث";
                ws.Cells["D1"].Value = "عنوان البحث";
                ws.Cells["E1"].Value = "تاريخ التقديم";
                ws.Cells["F1"].Value = "القرار النهائي للجنة";

                using (var range = ws.Cells["A1:F1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.DarkGreen);
                    range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                int row = 2;
                int counter = 1;
                foreach (var res in committee.Researches.OrderBy(r => r.Trainee.ArabicName))
                {
                    ws.Cells[row, 1].Value = counter++;
                    ws.Cells[row, 2].Value = res.Trainee?.TraineeSerialNo;
                    ws.Cells[row, 3].Value = res.Trainee?.ArabicName;
                    ws.Cells[row, 4].Value = res.Title;
                    ws.Cells[row, 5].Value = res.SubmissionDate.ToString("yyyy-MM-dd");
                    ws.Cells[row, 6].Value = res.Status;
                    ws.Cells[row, 6].Style.Font.Bold = true;
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    if (res.Status == "مقبول" || res.Status == "مكتمل")
                        ws.Cells[row, 6].Style.Font.Color.SetColor(System.Drawing.Color.Green);
                    else if (res.Status == "مرفوض")
                        ws.Cells[row, 6].Style.Font.Color.SetColor(System.Drawing.Color.Red);
                    else
                        ws.Cells[row, 6].Style.Font.Color.SetColor(System.Drawing.Color.DarkOrange);

                    row++;
                }

                ws.Cells.AutoFitColumns();
                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                string fileName = $"نتائج_الأبحاث_{committee.CommitteeName}_{DateTime.Now:yyyyMMdd}.xlsx";
                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}