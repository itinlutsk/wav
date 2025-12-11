
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ShopLviv.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.AspNet.Identity.Owin;
using Grpc.Core;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Net.Http;
using System.Threading.Tasks;




namespace ShopLviv.Controllers
{
    

    public class CatalogController : BaseController
    {
        

        public CatalogController() 
        {
            ViewBag.Categories = CategoryInfo.LoadCategory();
        }
      
        public ActionResult Index(int id = 2)
        {
            ViewBag.CategoryId = id;
            var res = ProductDto.GetProductsByCategory(id.ToString());

            ViewBag.Category = res.FirstOrDefault().CategoryName;
            ViewBag.Products = res;
            ViewBag.Pr = res.Count();

            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();     
        }

        



    }
}