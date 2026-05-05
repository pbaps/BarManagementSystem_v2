using BarManagementSystem_v2.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Services;
using System.Collections.Generic;
using System.IO;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class CommitteesController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // ============================================================
        // 1. عرض جميع اللجان (لجان الشكاوى، التأديب، الخ)
        // ============================================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Committees_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var committees = db.Committees.Include(c => c.PanelMembers).ToList();
            return View(committees);
        }

        // ============================================================
        // 2. إنشاء لجنة جديدة
        // ============================================================
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Committees_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            return View(new Committee { IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Committee committee)
        {
            if (!PermissionHelper.HasPermission("Committees_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                db.Committees.Add(committee);
                db.SaveChanges();
                AuditService.LogAction("Create Committee", "Committees", $"Created Committee: {committee.Name}");
                TempData["SweetSuccess"] = $"تم إنشاء لجنة ({committee.Name}) بنجاح.";
                return RedirectToAction("Index");
            }
            return View(committee);
        }

        // ============================================================
        // 3. تفاصيل ومكتبة اللجنة (Cases & Members)
        // ============================================================
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("Committees_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committee = db.Committees
                .Include(c => c.PanelMembers)
                .Include(c => c.Cases)
                .FirstOrDefault(c => c.Id == id);

            if (committee == null) return HttpNotFound();

            ViewBag.ActiveLawyers = new SelectList(db.GraduateApplications.Where(g => g.ApplicationStatus.Name == "محامي مزاول"), "Id", "ArabicName");
            return View(committee);
        }

        // ============================================================
        // 4. إضافة عضو للجنة
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddMember(int committeeId, int? lawyerId, string role)
        {
            if (!PermissionHelper.HasPermission("Committees_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (lawyerId.HasValue && !string.IsNullOrEmpty(role))
            {
                // منع التكرار
                if (!db.CommitteePanelMembers.Any(m => m.CommitteeId == committeeId && m.LawyerId == lawyerId))
                {
                    var newMember = new CommitteePanelMember
                    {
                        CommitteeId = committeeId,
                        LawyerId = lawyerId,
                        Role = role,
                        JoinDate = DateTime.Now,
                        IsActive = true
                    };
                    db.CommitteePanelMembers.Add(newMember);
                    db.SaveChanges();
                    AuditService.LogAction("Add Committee Member", "Committees", $"Added Lawyer ID {lawyerId} to Committee {committeeId}");
                    TempData["SweetSuccess"] = "تم إضافة العضو بنجاح.";
                }
                else
                {
                    TempData["SweetError"] = "هذا المحامي عضو بالفعل في هذه اللجنة.";
                }
            }
            return RedirectToAction("Details", new { id = committeeId });
        }

        // ============================================================
        // 5. فتح ملف قضية/شكوى جديدة
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateCase(int committeeId, string subject, string sourceType, string complainantName, int? targetLawyerId)
        {
            if (!PermissionHelper.HasPermission("Committees_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var year = DateTime.Now.Year;
            var caseCount = db.CommitteeCases.Count(c => c.CommitteeId == committeeId && c.CreatedDate.Year == year);
            string caseNumber = $"C{committeeId}-{year}-{(caseCount + 1).ToString("D3")}";

            var newCase = new CommitteeCase
            {
                CommitteeId = committeeId,
                CaseNumber = caseNumber,
                Subject = subject,
                SourceType = sourceType,
                ComplainantName = complainantName,
                TargetLawyerId = targetLawyerId,
                Status = "جديد - قيد الدراسة",
                CreatedDate = DateTime.Now
            };

            db.CommitteeCases.Add(newCase);
            db.SaveChanges();

            AuditService.LogAction("Create Case", "Committees", $"Created Case {caseNumber} in Committee {committeeId}");
            TempData["SweetSuccess"] = $"تم فتح ملف القضية برقم ({caseNumber}) بنجاح.";

            return RedirectToAction("Details", new { id = committeeId });
        }

        // ============================================================
        // 6. إدارة تفاصيل القضية وجلساتها (Case Details)
        // ============================================================
        public ActionResult CaseDetails(int? id)
        {
            if (!PermissionHelper.HasPermission("Committees_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var committeeCase = db.CommitteeCases
                .Include(c => c.Committee)
                .Include(c => c.Sessions)
                .Include(c => c.Documents)
                .FirstOrDefault(c => c.Id == id);

            if (committeeCase == null) return HttpNotFound();

            if (committeeCase.TargetLawyerId.HasValue)
            {
                var lawyer = db.GraduateApplications.Find(committeeCase.TargetLawyerId);
                ViewBag.TargetLawyerName = lawyer?.ArabicName ?? "غير محدد";
            }

            return View(committeeCase);
        }

 
        // 7. إضافة جلسة تحقيق للقضية
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddCaseSession(int caseId, DateTime sessionDate, string title, string minutes, string interimDecision)
        {
            if (!PermissionHelper.HasPermission("Committees_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var newSession = new CaseSession
            {
                CommitteeCaseId = caseId,
                SessionDate = sessionDate,
                Title = title,
                Minutes = minutes, // 💡 حفظ المجريات في قاعدة البيانات
                InterimDecision = interimDecision,
                IsCompleted = true
            };

            db.CaseSessions.Add(newSession);

            var cCase = db.CommitteeCases.Find(caseId);
            if (cCase != null && cCase.Status == "جديد - قيد الدراسة") cCase.Status = "جاري التحقيق والمداولة";

            db.SaveChanges();
            TempData["SweetSuccess"] = "تم إضافة الجلسة ومحضرها إلى سجل القضية بنجاح.";
            return RedirectToAction("CaseDetails", new { id = caseId });
        }

        // ============================================================
        // 8. رفع مستند للقضية
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadCaseDocument(int caseId, string description, HttpPostedFileBase file)
        {
            if (!PermissionHelper.HasPermission("Committees_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (file != null && file.ContentLength > 0)
            {
                string uploadPath = Server.MapPath("~/Uploads/CaseDocuments/");
                if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                var fileName = $"Case_{caseId}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var physicalPath = Path.Combine(uploadPath, fileName);
                file.SaveAs(physicalPath);

                var doc = new CaseDocument
                {
                    CommitteeCaseId = caseId,
                    Description = description,
                    FilePath = "/Uploads/CaseDocuments/" + fileName,
                    UploadDate = DateTime.Now
                };

                db.CaseDocuments.Add(doc);
                db.SaveChanges();
                TempData["SweetSuccess"] = "تم رفع المستند بنجاح.";
            }
            return RedirectToAction("CaseDetails", new { id = caseId });
        }

        // ============================================================
        // 9. رفع التوصية النهائية لمجلس النقابة
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitToCouncil(int caseId, string finalRecommendation, HttpPostedFileBase signedReport)
        {
            if (!PermissionHelper.HasPermission("Committees_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var cCase = db.CommitteeCases.Include(c => c.Committee).FirstOrDefault(c => c.Id == caseId);
            if (cCase == null) return HttpNotFound();

            cCase.FinalRecommendation = finalRecommendation;
            cCase.Status = "مرفوع للمجلس (بانتظار القرار)";

            string docPath = "";
            if (signedReport != null && signedReport.ContentLength > 0)
            {
                string uploadPath = Server.MapPath("~/Uploads/AgendaAttachments/");
                if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                var fileName = $"Report_{cCase.CaseNumber}_{Guid.NewGuid()}{Path.GetExtension(signedReport.FileName)}";
                var physicalPath = Path.Combine(uploadPath, fileName);
                signedReport.SaveAs(physicalPath);
                docPath = "/Uploads/AgendaAttachments/" + fileName;
            }

            // 💡 الإجراء السحري: تصدير التوصية كبند آلي في صندوق "المنسق" لجلسة المجلس القادمة
            var agendaItem = new AgendaItem
            {
                Title = $"توصية {cCase.Committee.Name} بخصوص ملف رقم {cCase.CaseNumber}",
                Description = finalRecommendation,
                RequestType = "إداري (لجان)",
                Source = "Committee",
                RequesterLawyerId = cCase.TargetLawyerId,
                CreatedByUserId = Session["UserId"]?.ToString(),
                IsApprovedForAgenda = true,
                CouncilDecisionType = "Pending",
                ExecutionStatus = "توصية مرفوعة من اللجنة",
                Attachments = new List<AgendaAttachment>()
            };

            if (!string.IsNullOrEmpty(docPath))
            {
                agendaItem.Attachments.Add(new AgendaAttachment
                {
                    FileName = "تقرير اللجنة الموّقع.pdf",
                    FilePath = docPath,
                    UploadedBy = Session["FullName"]?.ToString()
                });
            }

            db.AgendaItems.Add(agendaItem);
            db.SaveChanges();

            AuditService.LogAction("Submit Case to Council", "Committees", $"Case {cCase.CaseNumber} submitted to council agenda.");
            TempData["SweetSuccess"] = "تم رفع التوصية كبند في صندوق المنسق لعرضه على مجلس النقابة بنجاح.";

            return RedirectToAction("CaseDetails", new { id = caseId });
        }

        // ============================================================
        // 10. بحث المحامين عبر AJAX
        // ============================================================
        [HttpGet]
        public JsonResult SearchLawyers(string term)
        {
            if (string.IsNullOrEmpty(term)) return Json(new { results = new List<object>() }, JsonRequestBehavior.AllowGet);
            int.TryParse(term, out int lawyerId);
            var lawyers = db.GraduateApplications
                .Where(g => g.ArabicName.Contains(term) || (lawyerId > 0 && g.Id == lawyerId))
                .Select(g => new { id = g.Id, text = g.ArabicName + " (ID: " + g.Id + ")" })
                .Take(20).ToList();
            return Json(new { results = lawyers }, JsonRequestBehavior.AllowGet);
        }



        // ============================================================
        // 11. طباعة التقرير النهائي (توصية اللجنة)
        // ============================================================
        public ActionResult PrintCaseReport(int id)
        {
            if (!PermissionHelper.HasPermission("Committees_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var cCase = db.CommitteeCases
                .Include(c => c.Committee)
                .Include(c => c.Committee.PanelMembers)
                .FirstOrDefault(c => c.Id == id);

            if (cCase == null) return HttpNotFound();

            if (cCase.TargetLawyerId.HasValue)
            {
                var lawyer = db.GraduateApplications.Find(cCase.TargetLawyerId);
                ViewBag.TargetLawyerName = lawyer?.ArabicName ?? "غير محدد";
            }

            return View(cCase);
        }

        // ============================================================
        // 12. طباعة محضر جلسة تحقيق
        // ============================================================
        public ActionResult PrintSessionMinutes(int id)
        {
            if (!PermissionHelper.HasPermission("Committees_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var session = db.CaseSessions
                .Include(s => s.CommitteeCase)
                .Include(s => s.CommitteeCase.Committee)
                .Include(s => s.CommitteeCase.Committee.PanelMembers)
                .FirstOrDefault(s => s.Id == id);

            if (session == null) return HttpNotFound();

            if (session.CommitteeCase.TargetLawyerId.HasValue)
            {
                var lawyer = db.GraduateApplications.Find(session.CommitteeCase.TargetLawyerId);
                ViewBag.TargetLawyerName = lawyer?.ArabicName ?? "غير محدد";
            }

            return View(session);
        }

        public ActionResult CouncilReferrals(int id) // ID الخاص باللجنة
        {
            var committee = db.Committees.Find(id);
            if (committee == null) return HttpNotFound();

            // جلب البنود التي أحالها المجلس لهذه اللجنة
            var referrals = db.AgendaItems
                .Include(i => i.CouncilSession)
                .Where(i => i.AssignedCommitteeId == id && i.CouncilDecisionType == "Study")
                .ToList();

            ViewBag.CommitteeName = committee.Name;
            ViewBag.CommitteeId = id;
            return View(referrals);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}