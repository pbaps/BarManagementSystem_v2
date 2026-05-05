using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using System.Web.Security;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    public class BaseController : Controller
    {
        // =========================================================================
        // 1. دوال التنبيهات المساعدة (لحل مشكلة GradingController)
        // =========================================================================
        protected void AlertSuccess(string message)
        {
            TempData["SuccessMessage"] = message;
        }

        protected void AlertError(string message)
        {
            TempData["ErrorMessage"] = message;
        }

        protected void AlertInfo(string message)
        {
            TempData["InfoMessage"] = message;
        }

        // =========================================================================
        // 2. منطق التحقق من الجلسة (Security & Session Check)
        // =========================================================================
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // التحقق مما إذا كان الإجراء مسموحاً للجميع (AllowAnonymous)
            var allowAnonymous = filterContext.ActionDescriptor.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).Any()
                              || filterContext.ActionDescriptor.ControllerDescriptor.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).Any();

            if (allowAnonymous)
            {
                base.OnActionExecuting(filterContext);
                return;
            }

            // التحقق من وجود الجلسة
            if (Session["UserId"] == null)
            {
                // إذا انتهت الجلسة، قم بتسجيل الخروج وتوجيه المستخدم لصفحة الدخول
                FormsAuthentication.SignOut();
                Session.Clear();
                Session.Abandon();

                if (filterContext.HttpContext.Request.IsAjaxRequest())
                {
                    filterContext.Result = new JsonResult
                    {
                        Data = new { success = false, message = "انتهت الجلسة، يرجى إعادة تسجيل الدخول." },
                        JsonRequestBehavior = JsonRequestBehavior.AllowGet
                    };
                }
                else
                {
                    filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary
                    {
                        { "controller", "AdminLogin" },
                        { "action", "SessionExpired" },
                        { "area", "Admin" },
                        { "returnUrl", filterContext.HttpContext.Request.RawUrl }
                    });
                }

                return;
            }

            // تمرير معلومات المستخدم للـ View دائماً
            ViewBag.CurrentUserName = Session["FullName"];
            ViewBag.CurrentUserType = Session["UserType"];

            base.OnActionExecuting(filterContext);
        }

        // =========================================================================
        // 3. دوال النظام المالي (مُعلقة مؤقتاً)
        // =========================================================================
        /* يمكنك إلغاء التعليق هنا لاحقاً عند إضافة الجداول المالية
        */
    }
}