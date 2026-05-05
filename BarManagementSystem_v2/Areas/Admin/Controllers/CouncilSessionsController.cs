using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using BarManagementSystem_v2.Helpers;
using System.Web;
using BarManagementSystem_v2.Services;
using System.IO;
using System.Net;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class CouncilSessionsController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // ============================================================
        // 1. عرض قائمة جلسات المجلس
        // ============================================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Council_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var sessions = db.CouncilSessions.OrderByDescending(s => s.SessionDate).ToList();
            return View(sessions);
        }

        // ============================================================
        // 2. إنشاء وفتح جلسة جديدة (GET)
        // ============================================================
        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var currentYear = DateTime.Now.Year;
            var lastSession = db.CouncilSessions.Where(s => s.Year == currentYear).OrderByDescending(s => s.SessionNumber).FirstOrDefault();
            var nextNum = (lastSession != null) ? lastSession.SessionNumber + 1 : 1;

            var model = new CouncilSession
            {
                Year = currentYear,
                SessionDate = DateTime.Now,
                SessionNumber = nextNum,
                Location = "مقر النقابة الرئيسي"
            };
            return View(model);
        }

        // ============================================================
        // 3. إنشاء وفتح جلسة جديدة (POST)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(CouncilSession councilSession)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (ModelState.IsValid)
            {
                db.CouncilSessions.Add(councilSession);
                db.SaveChanges();

                AuditService.LogAction("Create Session", "CouncilSessions", $"Created Session #{councilSession.SessionNumber}/{councilSession.Year}");
                TempData["SweetSuccess"] = $"تم فتح الجلسة رقم ({councilSession.SessionNumber}) بنجاح.";

                return RedirectToAction("Details", new { id = councilSession.Id });
            }
            return View(councilSession);
        }

        // ============================================================
        // 4. عرض تفاصيل الجلسة وغرفة العمليات
        // ============================================================
 
        public ActionResult Details(int? id)
        {
            if (!PermissionHelper.HasPermission("Council_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var session = db.CouncilSessions
                .Include(s => s.AgendaItems.Select(ai => ai.Attachments))
                .Include(s => s.Attendees)
                .FirstOrDefault(s => s.Id == id);

            if (session == null) return HttpNotFound();

            // 💡 التعديل هنا: جلب جميع الأعضاء الفعالين لإرسالهم لقائمة الإحالة
            var allActiveMembers = db.BoardMembers.Where(m => m.IsActive).ToList();

            // إرسال الـ Id كقيمة، والـ Name كنص للعرض
            ViewBag.CouncilMembersList = new SelectList(allActiveMembers, "Id", "Name");

            ViewBag.CommitteesList = new SelectList(db.Committees.Where(c => c.IsActive), "Id", "Name");

            return View(session);
        }

        // ============================================================
        // 5. اتخاذ قرار في بند معين
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveDecision(int itemId, string decisionType, string decisionText, string assignedMember, int? assignedCommitteeId, bool isVisibleToRequester = false)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var item = db.AgendaItems.Find(itemId);
            if (item == null) return HttpNotFound();

            item.CouncilDecisionType = decisionType;
            item.DecisionText = decisionText;
            item.IsVisibleToRequester = isVisibleToRequester;

            // 💡 التعديل الجوهري: حفظ بيانات التعيين فعلياً في قاعدة البيانات 💡
            if (decisionType == "Study")
            {
 
                item.AssignedCommitteeId = assignedCommitteeId;
                item.AssignedMemberName = assignedMember; // حفظ اسم أو رقم العضو

                if (assignedCommitteeId.HasValue)
                {
                    var committee = db.Committees.Find(assignedCommitteeId);
                    item.ExecutionStatus = $"محال للدراسة لدى: {committee.Name}";
                }
                else if (!string.IsNullOrEmpty(assignedMember))
                {
                    // محاولة جلب الاسم الفعلي في حال كانت القائمة المنسدلة ترسل الـ ID
                    int memberId;
                    if (int.TryParse(assignedMember, out memberId))
                    {
                        var member = db.BoardMembers.Find(memberId);
                        item.ExecutionStatus = $"قيد الدراسة طرف عضو المجلس: {(member != null ? member.Name : assignedMember)}";
                    }
                    else
                    {
                        item.ExecutionStatus = $"قيد الدراسة طرف عضو المجلس: {assignedMember}";
                    }
                }
                else
                {
                    item.ExecutionStatus = "قيد الدراسة (لم يحدد المسؤول)";
                }
            }
            else
            {
                // تصفير حقول الدراسة إذا تغير القرار
                item.AssignedCommitteeId = null;
                item.AssignedMemberName = null;

                if (decisionType == "Approved" || decisionType == "Modified") item.ExecutionStatus = "بانتظار التعيين للتنفيذ";
                else if (decisionType == "Rejected") item.ExecutionStatus = "مرفوض - لا يتطلب إجراء";
                else if (decisionType == "Postponed") item.ExecutionStatus = "مؤجل";
                else item.ExecutionStatus = "قيد الدراسة";
            }

            db.SaveChanges();
            AuditService.LogAction("Make Decision", "CouncilSessions", $"Decision on Item {itemId}: {decisionType}");

            TempData["SweetSuccess"] = "تم حفظ القرار وتعيين جهة الدراسة بنجاح.";
            return RedirectToAction("Details", new { id = item.CouncilSessionId });
        }

        // ============================================================
        // 6. إضافة بند يدوياً من الشاشة
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddManualItem(int sessionId, string title, string description, string requestType, int? RequesterLawyerId, IEnumerable<HttpPostedFileBase> attachments)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var item = new AgendaItem
            {
                CouncilSessionId = sessionId,
                Title = title,
                Description = description,
                RequestType = requestType,
                Source = "Manual",
                CreatedByUserId = Session["UserId"]?.ToString(),
                IsApprovedForAgenda = true,
                CouncilDecisionType = "Pending",
                RequesterLawyerId = RequesterLawyerId,
                ExecutionStatus = "مدرج في الجدول",
                Attachments = new List<AgendaAttachment>()
            };

            if (attachments != null)
            {
                string uploadPath = Server.MapPath("~/Uploads/AgendaAttachments/");
                if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                foreach (var file in attachments)
                {
                    if (file != null && file.ContentLength > 0)
                    {
                        var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                        var physicalPath = Path.Combine(uploadPath, fileName);
                        file.SaveAs(physicalPath);

                        item.Attachments.Add(new AgendaAttachment
                        {
                            FileName = file.FileName,
                            FilePath = "/Uploads/AgendaAttachments/" + fileName,
                            UploadedBy = Session["FullName"]?.ToString()
                        });
                    }
                }
            }

            db.AgendaItems.Add(item);
            db.SaveChanges();

            AuditService.LogAction("Add Agenda Item", "CouncilSessions", $"Added item '{title}' to Session ID {sessionId}");
            TempData["SweetSuccess"] = "تم إضافة البند للجدول بنجاح.";
            return RedirectToAction("Details", new { id = sessionId });
        }

        // ============================================================
        // 7. حذف بند من الجدول (قبل اتخاذ قرار)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteAgendaItem(int itemId)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var item = db.AgendaItems.Include(i => i.CouncilSession).FirstOrDefault(i => i.Id == itemId);
            if (item == null) return HttpNotFound();

            int? returnSessionId = item.CouncilSessionId;

            if (item.CouncilDecisionType == "Pending" && (item.CouncilSession == null || !item.CouncilSession.IsFinalized))
            {
                db.AgendaItems.Remove(item);
                db.SaveChanges();
                AuditService.LogAction("Delete Agenda Item", "CouncilSessions", $"Deleted Item {itemId}");
                TempData["SweetSuccess"] = "تم إزالة البند بنجاح.";
            }

            if (returnSessionId != null) return RedirectToAction("Details", new { id = returnSessionId });
            return RedirectToAction("Index", "CoordinatorInbox");
        }

        // ============================================================
        // 8. إغلاق الجلسة وترحيل البنود
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CloseSession(int id)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var session = db.CouncilSessions.Find(id);
            if (session == null) return HttpNotFound();

            if (!session.IsFinalized)
            {
                session.IsFinalized = true;
                var itemsToCarryOver = db.AgendaItems.Include(i => i.Attachments)
                    .Where(i => i.CouncilSessionId == id && (i.CouncilDecisionType == "Postponed" || i.CouncilDecisionType == "Study")).ToList();

                int clonedCount = 0;
                foreach (var oldItem in itemsToCarryOver)
                {
                    var newItem = new AgendaItem
                    {
                        CouncilSessionId = null, // يُرحّل للوارد
                        Title = oldItem.Title,
                        Description = oldItem.Description,
                        RequestType = oldItem.RequestType,
                        Source = oldItem.Source,
                        RequesterLawyerId = oldItem.RequesterLawyerId,
                        CreatedByUserId = Session["UserId"]?.ToString(),
                        IsApprovedForAgenda = true,
                        CouncilDecisionType = "Pending",
                        ExecutionStatus = (oldItem.CouncilDecisionType == "Study") ? $"معاد للدراسة (من جلسة {session.SessionNumber})" : $"مؤجل (من جلسة {session.SessionNumber})",
                        Attachments = new List<AgendaAttachment>()
                    };

                    if (oldItem.Attachments != null)
                    {
                        foreach (var oldAtt in oldItem.Attachments)
                        {
                            newItem.Attachments.Add(new AgendaAttachment { FileName = oldAtt.FileName, FilePath = oldAtt.FilePath, UploadedBy = "System (Cloned)" });
                        }
                    }
                    db.AgendaItems.Add(newItem);
                    clonedCount++;
                }
                db.SaveChanges();

                AuditService.LogAction("Close Session", "CouncilSessions", $"Finalized Session {id}. Cloned {clonedCount} items.");
                TempData["SweetSuccess"] = $"تم إغلاق الجلسة نهائياً وتم ترحيل ({clonedCount}) بند إلى الوارد للبت فيها لاحقاً.";
            }
            return RedirectToAction("Details", new { id = id });
        }

        // ============================================================
        // 9. تسجيل الحضور والغياب
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddAttendee(int sessionId, string memberName, bool isPresent, string notes)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            if (!string.IsNullOrEmpty(memberName))
            {
                bool alreadyExists = db.SessionAttendances.Any(a => a.CouncilSessionId == sessionId && a.MemberName == memberName);
                if (!alreadyExists)
                {
                    var attendance = new SessionAttendance
                    {
                        CouncilSessionId = sessionId,
                        MemberName = memberName,
                        IsPresent = isPresent,
                        Notes = notes
                    };
                    db.SessionAttendances.Add(attendance);
                    db.SaveChanges();

                    AuditService.LogAction("Add Attendee", "CouncilSessions", $"Added {memberName} (Present: {isPresent}) to Session {sessionId}");
                    TempData["SweetSuccess"] = "تم إضافة العضو لسجل الحضور بنجاح.";
                }
                else
                {
                    TempData["SweetError"] = "هذا العضو مسجل مسبقاً.";
                }
            }
            return RedirectToAction("Details", new { id = sessionId });
        }

        // ============================================================
        // 10. رفع ملف المحضر الموّقع نهائياً
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UploadSignedMinutes(int sessionId, HttpPostedFileBase file)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var session = db.CouncilSessions.Find(sessionId);
            if (session == null) return HttpNotFound();

            if (file != null && file.ContentLength > 0)
            {
                string uploadPath = Server.MapPath("~/Uploads/SignedMinutes/");
                if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                var fileName = $"Session_{session.Id}_{session.Year}_{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var physicalPath = Path.Combine(uploadPath, fileName);
                file.SaveAs(physicalPath);

                session.SignedMinutesPath = "/Uploads/SignedMinutes/" + fileName;
                db.SaveChanges();

                AuditService.LogAction("Upload Signed Minutes", "CouncilSessions", $"Uploaded minutes for Session {sessionId}");
                TempData["SweetSuccess"] = "تم أرشفة المحضر الموّقع بنجاح.";
            }

            return RedirectToAction("Details", new { id = sessionId });
        }

        // ============================================================
        // 11. بحث المحامين عبر AJAX
        // ============================================================
        [HttpGet]
        public JsonResult SearchLawyers(string term)
        {
            if (string.IsNullOrEmpty(term)) return Json(new { results = new List<object>() }, JsonRequestBehavior.AllowGet);

            int.TryParse(term, out int lawyerId);

            var lawyers = db.GraduateApplications
                .Where(g => g.ArabicName.Contains(term) || (lawyerId > 0 && g.Id == lawyerId))
                .Select(g => new {
                    id = g.Id,
                    text = g.ArabicName + " (ID: " + g.Id + ")"
                })
                .Take(20)
                .ToList();

            return Json(new { results = lawyers }, JsonRequestBehavior.AllowGet);
        }


        // ============================================================
        // 12. دوال الطباعة للمحضر والقرارات الفردية
        // ============================================================
        public ActionResult PrintAgenda(int id)
        {
            if (!PermissionHelper.HasPermission("Council_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var session = db.CouncilSessions
                .Include(s => s.AgendaItems)
                .Include(s => s.Attendees)
                .FirstOrDefault(s => s.Id == id);

            if (session == null) return HttpNotFound();

            AuditService.LogAction("Print Agenda", "CouncilSessions", $"Printed minutes for Session {id}");
            return View(session);
        }

        // 💡 ابقِ على هذه الدالة فقط، واحذف أي دالة PrintDecision(int id) أخرى
        public ActionResult PrintDecision(int id, string mode = "All")
        {
            if (!PermissionHelper.HasPermission("Council_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var agendaItem = db.AgendaItems
                .Include(a => a.CouncilSession)
                .Include(a => a.CouncilSession.Attendees)
                .FirstOrDefault(a => a.Id == id);

            if (agendaItem == null) return HttpNotFound();

            // جلب قائمة أعضاء المجلس الرسمية من جدول BoardMembers لضمان الترتيب والصفة
            var officialBoard = db.BoardMembers.Where(m => m.IsActive).OrderBy(m => m.Id).ToList();
            ViewBag.OfficialBoard = officialBoard;

            // جلب نائب النقيب تحديداً
            var vicePresident = officialBoard.FirstOrDefault(m => m.Title.Contains("نائب"));
            ViewBag.VicePresident = vicePresident;

            ViewBag.PrintMode = mode; // All أو Vice

            return View(agendaItem);
        }





        // ============================================================
        // 6.5. تعديل بند (تمت إضافته يدوياً)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditAgendaItem(int itemId, string title, string description, string requestType, int? RequesterLawyerId)
        {
            if (!PermissionHelper.HasPermission("Council_Edit") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var item = db.AgendaItems.Find(itemId);
            if (item == null) return HttpNotFound();

            // يُسمح بالتعديل فقط إذا لم يُتخذ قرار بعد (Pending) 
            if (item.CouncilDecisionType == "Pending")
            {
                item.Title = title;
                item.Description = description;
                item.RequestType = requestType;
                item.RequesterLawyerId = RequesterLawyerId;

                db.SaveChanges();
                AuditService.LogAction("Edit Agenda Item", "CouncilSessions", $"Edited item ID {itemId}");
                TempData["SweetSuccess"] = "تم تعديل تفاصيل البند بنجاح.";
            }
            else
            {
                TempData["SweetError"] = "عفواً، لا يمكن تعديل بند تم اتخاذ قرار بشأنه.";
            }

            return RedirectToAction("Details", new { id = item.CouncilSessionId });
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}