using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace ShopLviv
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
            routes.MapMvcAttributeRoutes();


            routes.MapRoute(
     name: "ProductDetails",
     url: "goods/{str}",
     defaults: new { controller = "Product", action = "Details", str = UrlParameter.Optional }
 );

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );

            routes.MapRoute(
               name: "Category",
               url: "{controller}/{action}/{categoryId}",
               defaults: new { controller = "Category", action = "Index", categoryId = UrlParameter.Optional }
           );

           
        }
    }
}
