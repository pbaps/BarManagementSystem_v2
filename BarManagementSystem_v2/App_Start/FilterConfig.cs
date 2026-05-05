using BarManagementSystem_v2.Filters;
using System.Web;
using System.Web.Mvc;

namespace BarManagementSystem_v2
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
         ///   filters.Add(new YearlyLockoutAttribute());
        }
    }
}
