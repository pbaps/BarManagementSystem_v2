using BarManagementSystem_v2.Models;
using System;

namespace BarManagementSystem_v2.Services
{
    public static class AuditService
    {
        public static void LogAction(string action, string controller, string details)
        {
            using (var db = new ApplicationDbContext())
            {
                var log = new AuditLog
                {
                    Action = action,
                    Controller = controller,
                    Details = details,
                    Timestamp = DateTime.Now,
                    // محاولة جلب الآي بي
                    IpAddress = System.Web.HttpContext.Current?.Request?.UserHostAddress
                };

                if (System.Web.HttpContext.Current?.Session["UserId"] != null)
                {
                    log.UserId = (int)System.Web.HttpContext.Current.Session["UserId"];
                }

                db.AuditLogs.Add(log);
                db.SaveChanges();
            }
        }
    }
}