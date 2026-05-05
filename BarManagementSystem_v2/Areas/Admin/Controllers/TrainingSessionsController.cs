using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class TrainingSessionsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index(int? courseId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (courseId == null) return RedirectToAction("Index", "TrainingCourses");

            var course = db.TrainingCourses.Include(c => c.Sessions).FirstOrDefault(c => c.Id == courseId);
            if (course == null) return HttpNotFound();

            ViewBag.CourseName = course.CourseName;
            ViewBag.CourseId = course.Id;
            return View(course.Sessions.OrderBy(s => s.SessionDate).ToList());
        }

        public ActionResult Create(int? courseId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Add")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (courseId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var course = db.TrainingCourses.Find(courseId);
            if (course == null) return HttpNotFound();

            var session = new TrainingSession { TrainingCourseId = course.Id, SessionDate = DateTime.Now };
            ViewBag.CourseName = course.CourseName;
            return View(session);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "TrainingCourseId,SessionTitle,InstructorName,SessionDate,CreditHours")] TrainingSession trainingSession)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Add")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (ModelState.IsValid)
            {
                db.TrainingSessions.Add(trainingSession);
                db.SaveChanges();
                AuditService.LogAction("Create Session", "TrainingSessions", $"Created session '{trainingSession.SessionTitle}' for Course ID {trainingSession.TrainingCourseId}");
                TempData["SuccessMessage"] = "تمت إضافة الجلسة بنجاح.";
                return RedirectToAction("Index", new { courseId = trainingSession.TrainingCourseId });
            }
            ViewBag.CourseName = db.TrainingCourses.Find(trainingSession.TrainingCourseId)?.CourseName;
            return View(trainingSession);
        }

        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var session = db.TrainingSessions.Include(s => s.TrainingCourse).FirstOrDefault(s => s.Id == id);
            if (session == null) return HttpNotFound();
            return View(session);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,TrainingCourseId,SessionTitle,InstructorName,SessionDate,CreditHours,TeamsMeetingUrl,TeamsMeetingId")] TrainingSession trainingSession)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (ModelState.IsValid)
            {
                db.Entry(trainingSession).State = EntityState.Modified;
                db.SaveChanges();
                AuditService.LogAction("Edit Session", "TrainingSessions", $"Updated session ID: {trainingSession.Id}");
                TempData["SuccessMessage"] = "تم حفظ التعديلات.";
                return RedirectToAction("Index", new { courseId = trainingSession.TrainingCourseId });
            }
            return View(trainingSession);
        }

        public ActionResult Delete(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Delete")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var session = db.TrainingSessions.Include(s => s.TrainingCourse).FirstOrDefault(s => s.Id == id);
            if (session == null) return HttpNotFound();
            return View(session);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Delete")) return RedirectToAction("AccessDenied", "AdminLogin");
            var session = db.TrainingSessions.Find(id);
            if (session != null)
            {
                int courseId = session.TrainingCourseId;
                var attendances = db.TraineeAttendances.Where(a => a.SessionId == id).ToList();
                if (attendances.Any()) db.TraineeAttendances.RemoveRange(attendances);

                db.TrainingSessions.Remove(session);
                db.SaveChanges();
                AuditService.LogAction("Delete Session", "TrainingSessions", $"Deleted session ID: {id} and its attendance records.");
                TempData["SuccessMessage"] = "تم حذف الجلسة وسجلات الحضور المرتبطة بها.";
                return RedirectToAction("Index", new { courseId = courseId });
            }
            return RedirectToAction("Index", "TrainingCourses");
        }

        // ============================================================
        // 5. إدارة رصد الحضور (Attendance Details)
        // ============================================================
        public ActionResult Details(int? id) // SessionId
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var session = db.TrainingSessions.Include(s => s.TrainingCourse).FirstOrDefault(s => s.Id == id);
            if (session == null) return HttpNotFound();

            // 1. جلب المتدربين المقيدين فقط
            var registeredTrainees = db.GraduateApplications
                .Where(a => a.ApplicationStatus.Name == "متدرب مقيد")
                .OrderBy(a => a.TraineeSerialNo).ToList();

            // 2. جلب الحضور المسجل مسبقاً
            var currentAttendance = db.TraineeAttendances.Where(a => a.SessionId == id).Select(a => a.TraineeId).ToList();

            var viewModel = new CourseDetailsViewModel
            {
                CourseId = session.TrainingCourseId,
                CourseName = session.TrainingCourse.CourseName,
                SessionId = session.Id,
                SessionTitle = session.SessionTitle,
                SessionDate = session.SessionDate,
                Trainees = registeredTrainees.Select(t => new TraineeAttendanceViewModel
                {
                    TraineeId = t.Id,
                    TraineeSerialNo = t.TraineeSerialNo,
                    TraineeName = t.ArabicName,
                    IsAttended = currentAttendance.Contains(t.Id)
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Details(CourseDetailsViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            if (ModelState.IsValid)
            {
                var existingAttendances = db.TraineeAttendances.Where(a => a.SessionId == viewModel.SessionId).ToList();
                int addedCount = 0, removedCount = 0;

                foreach (var traineeVM in viewModel.Trainees)
                {
                    var existingRecord = existingAttendances.FirstOrDefault(a => a.TraineeId == traineeVM.TraineeId);
                    if (traineeVM.IsAttended)
                    {
                        if (existingRecord == null)
                        {
                            db.TraineeAttendances.Add(new TraineeAttendance
                            {
                                SessionId = viewModel.SessionId,
                                TraineeId = traineeVM.TraineeId,
                                Status = "حاضر",
                                AttendanceTime = DateTime.Now
                            });
                            addedCount++;
                        }
                    }
                    else
                    {
                        if (existingRecord != null)
                        {
                            db.TraineeAttendances.Remove(existingRecord);
                            removedCount++;
                        }
                    }
                }
                db.SaveChanges();
                AuditService.LogAction("Record Attendance", "TrainingSessions", $"Session ID {viewModel.SessionId} - Added: {addedCount}, Removed: {removedCount}.");
                TempData["SuccessMessage"] = "تم حفظ كشف الحضور بنجاح.";
                return RedirectToAction("Index", new { courseId = viewModel.CourseId });
            }
            return View(viewModel);
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}