using BarManagementSystem_v2.Models;
using System;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Controllers
{
    // 💡 السماح للجميع بالوصول لهذه الشاشة (قضاة، شرطة، مواطنين) بدون تسجيل دخول
    [AllowAnonymous]
    public class PublicController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        [HttpGet]
        public ActionResult Verify(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return HttpNotFound("رقم الهوية غير صالح.");

            // البحث عن المحامي برقم الهوية أو رقم النقابة
            var lawyer = db.GraduateApplications
                .Include(a => a.ApplicationStatus)
                .FirstOrDefault(a => a.NationalIdNumber == id || a.MembershipId == id);

            // إذا لم يتم العثور على الملف
            if (lawyer == null)
            {
                ViewBag.IsValid = false;
                ViewBag.Message = "لا يوجد محامي مسجل بهذا الرقم في سجلات النقابة.";
                return View();
            }

            // 💡 التحقق من أن المحامي مزاول فعلاً للعمل
            bool isValid = lawyer.ApplicationStatus?.Name == "محامي مزاول";

            ViewBag.IsValid = isValid;
            return View(lawyer);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}