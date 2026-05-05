using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

 

namespace BarManagementSystem_v2.Controllers
{
    // السماح للجميع بالدخول لهذه الصفحة دون تسجيل دخول
    [AllowAnonymous]
    public class MaintenanceController : Controller
    {
        public ActionResult SystemLocked()
        {
            return View();
        }
    }
}