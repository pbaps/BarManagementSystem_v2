using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Services;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class TrainingCoursesController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View")) return RedirectToAction("AccessDenied", "AdminLogin");
            var courses = db.TrainingCourses.Include(c => c.Sessions).ToList();
            return View(courses);
        }

        public ActionResult Create()
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Add")) return RedirectToAction("AccessDenied", "AdminLogin");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Id,CourseName,Description")] TrainingCourse trainingCourse)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Add")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (ModelState.IsValid)
            {
                db.TrainingCourses.Add(trainingCourse);
                db.SaveChanges();
                AuditService.LogAction("Create Course", "TrainingCourses", $"Created course: {trainingCourse.CourseName}");
                TempData["SuccessMessage"] = "تمت إضافة الدورة بنجاح.";
                return RedirectToAction("Index");
            }
            return View(trainingCourse);
        }

        public ActionResult Edit(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            TrainingCourse trainingCourse = db.TrainingCourses.Find(id);
            if (trainingCourse == null) return HttpNotFound();
            return View(trainingCourse);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,CourseName,Description")] TrainingCourse trainingCourse)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (ModelState.IsValid)
            {
                db.Entry(trainingCourse).State = EntityState.Modified;
                db.SaveChanges();
                AuditService.LogAction("Edit Course", "TrainingCourses", $"Updated course ID: {trainingCourse.Id}");
                TempData["SuccessMessage"] = "تم تعديل بيانات الدورة بنجاح.";
                return RedirectToAction("Index");
            }
            return View(trainingCourse);
        }

        public ActionResult Delete(int? id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Delete")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            TrainingCourse trainingCourse = db.TrainingCourses.Find(id);
            if (trainingCourse == null) return HttpNotFound();
            return View(trainingCourse);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Delete")) return RedirectToAction("AccessDenied", "AdminLogin");
            TrainingCourse trainingCourse = db.TrainingCourses.Include(c => c.Sessions).FirstOrDefault(c => c.Id == id);
            if (trainingCourse != null)
            {
                if (trainingCourse.Sessions.Any()) db.TrainingSessions.RemoveRange(trainingCourse.Sessions);
                db.TrainingCourses.Remove(trainingCourse);
                db.SaveChanges();
                AuditService.LogAction("Delete Course", "TrainingCourses", $"Deleted course ID: {id} and its sessions.");
                TempData["SuccessMessage"] = "تم حذف الدورة والجلسات المرتبطة بها.";
            }
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}