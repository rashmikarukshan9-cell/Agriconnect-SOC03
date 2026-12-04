using System.Web;
using System.Web.Mvc;

namespace AgriConnect.FarmerServvice
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
        }
    }
}
