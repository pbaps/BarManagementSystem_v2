using BarManagementSystem_v2.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Controllers
{
    // السماح بالوصول بدون تسجيل دخول ليتمكن أي شخص يمسح الـ QR من رؤية النتيجة
    [AllowAnonymous]
    public class VerifyController : Controller
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // GET: Verify/Voucher/1046
        public ActionResult Voucher(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // جلب القسيمة مع تفاصيلها
            var voucher = db.PaymentVouchers
                .Include(v => v.GraduateApplication)
                .Include(v => v.VoucherDetails.Select(d => d.FeeType))
                .Include(v => v.VoucherDetails.Select(d => d.BankAccount))
                .FirstOrDefault(v => v.Id == id);

            // تمرير النتيجة للواجهة (حتى لو كانت null لنظهر رسالة "قسيمة مزورة")
            return View(voucher);
        }



 
 

            // رابط التحقق من الإفادة: /Verify/Certificate/CERT-2026-8
            [HttpGet]
            public ActionResult Certificate(string id)
            {
                if (string.IsNullOrEmpty(id)) return HttpNotFound();

                // استخراج الرقم التعريفي من النص (CERT-2026-8)
                var parts = id.Split('-');
                if (parts.Length < 3) return HttpNotFound();

                int traineeId = int.Parse(parts[2]);

                var trainee = db.GraduateApplications
                    .Include(t => t.ApplicationStatus)
                    .Include(t => t.Supervisor)
                    .FirstOrDefault(t => t.Id == traineeId);

                if (trainee == null) return HttpNotFound();

                return View(trainee);
            }

 

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}