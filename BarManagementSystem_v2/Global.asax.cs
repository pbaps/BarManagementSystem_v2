using System;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace BarManagementSystem_v2
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AntiForgeryConfig.SuppressIdentityHeuristicChecks = true;

            // 💡 استخدمنا المسار الكامل لتجنب خطأ CS1503
            System.Web.Http.GlobalConfiguration.Configure(WebApiConfig.Register);

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

        ///    System.Data.Entity.Database.SetInitializer(new System.Data.Entity.MigrateDatabaseToLatestVersion<BarManagementSystem_v2.Models.ApplicationDbContext, BarManagementSystem_v2.Migrations.Configuration>());
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            Exception exception = Server.GetLastError();

            if (exception is System.Web.Mvc.HttpAntiForgeryException)
            {
                Server.ClearError();
                Response.Redirect("~/Members/Account/SessionExpired");
            }
        }
    }
}