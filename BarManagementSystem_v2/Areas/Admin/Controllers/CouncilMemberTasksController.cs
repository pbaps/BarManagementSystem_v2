using BarManagementSystem_v2.Models;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Services;
using System.Web;
using System.IO;
using System;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class CouncilMemberTasksController : BaseController
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("Council_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            int? boardMemberId = Session["BoardMemberId"] as int?;

            if (!boardMemberId.HasValue)
            {
                ViewBag.NoAccessMessage = "حسابك غير مرتبط بعضوية في مجلس النقابة.";
                return View(new List<AgendaItem>());
            }

            string memberIdStr = boardMemberId.ToString();
            var currentMember = db.BoardMembers.Find(boardMemberId);
            string memberNameStr = currentMember != null ? currentMember.Name : "";

            // 1. طلبات قيد الدراسة الحالية (التي لم يرد عليها العضو بعد)
            var activeTasks = db.AgendaItems
                .Include(i => i.CouncilSession)
                .Include(i => i.Attachments)
                .Where(i => i.CouncilDecisionType == "Study" &&
                           (i.AssignedMemberName == memberIdStr || i.AssignedMemberName == memberNameStr))
                .OrderByDescending(i => i.Id)
                .ToList();

            // 2. طلبات تمت دراستها سابقاً (التي تحتوي على ملاحظات دراسة من العضو وليست في حالة Study حالياً)
            var completedTasks = db.AgendaItems
                .Include(i => i.CouncilSession)
                .Include(i => i.Attachments)
                .Where(i => i.CouncilDecisionType != "Study" && // خرجت من مرحلة الدراسة
                           !string.IsNullOrEmpty(i.EmployeeStudyNotes) && // لكن تم كتابة رد عليها
                           (i.AssignedMemberName == memberIdStr || i.AssignedMemberName == memberNameStr))
                .OrderByDescending(i => i.Id)
                .ToList();

            // نرسل القائمة الثانية عبر ViewBag أو يمكنك إنشاء ViewModel مخصص
            ViewBag.CompletedTasks = completedTasks;

            return View(activeTasks);
        }

        // ============================================================
        // دالة جديدة: إرسال رد العضو (مذكرة الرد) وإعادتها لأمين السر
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitStudyReply(int itemId, string studyNotes, HttpPostedFileBase replyAttachment)
        {
            if (!PermissionHelper.HasPermission("Council_View") && !PermissionHelper.HasPermission("System_Admin"))
                return RedirectToAction("AccessDenied", "AdminLogin", new { area = "Admin" });

            var item = db.AgendaItems.Find(itemId);
            if (item == null) return HttpNotFound();

            // 1. تحديث حالة البند
            item.EmployeeStudyNotes = studyNotes;
            item.CouncilDecisionType = "Pending"; // إعادة البند لـ "بانتظار القرار" ليعود لصندوق أمين السر
            item.ExecutionStatus = "أعيد للسكرتير (تمت دراسته)";

            // 2. معالجة المرفق (إن وجد)
            if (replyAttachment != null && replyAttachment.ContentLength > 0)
            {
                string uploadPath = Server.MapPath("~/Uploads/AgendaAttachments/");
                if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                var fileName = $"StudyReply_{item.Id}_{Guid.NewGuid()}{Path.GetExtension(replyAttachment.FileName)}";
                var physicalPath = Path.Combine(uploadPath, fileName);
                replyAttachment.SaveAs(physicalPath);

                // إضافة المرفق لسجل الملفات الخاص بالبند
                db.AgendaAttachments.Add(new AgendaAttachment
                {
                    AgendaItemId = item.Id,
                    FileName = "مذكرة رد (عضو المجلس)",
                    FilePath = "/Uploads/AgendaAttachments/" + fileName,
                    UploadedBy = Session["FullName"]?.ToString()
                });
            }

            db.SaveChanges();
            AuditService.LogAction("Submit Study Reply", "CouncilMemberTasks", $"Member replied to AgendaItem #{itemId}");

            TempData["SweetSuccess"] = "تم إرسال مذكرة الرد وإحالة الملف لأمانة السر بنجاح.";
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}