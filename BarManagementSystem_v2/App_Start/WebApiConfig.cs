using System.Web.Http;

namespace BarManagementSystem_v2
{
    public static class WebApiConfig
    {
        // 💡 استخدمنا المسار الكامل لمنع تعارض الأسماء في مشروعك
        public static void Register(System.Web.Http.HttpConfiguration config)
        {
            // تفعيل التوجيه بالخصائص
            config.MapHttpAttributeRoutes();

            // التوجيه الافتراضي
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = System.Web.Http.RouteParameter.Optional }
            );

            // إجبار النظام على إرجاع JSON
            config.Formatters.Remove(config.Formatters.XmlFormatter);
        }
    }
}