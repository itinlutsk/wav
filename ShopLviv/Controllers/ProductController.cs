using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ShopLviv.Core;
using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace ShopLviv.Controllers
{
    public class ProductController : Controller
    {

        public ProductController()
        {
            ViewBag.Categories = CategoryInfo.LoadCategory();
        }

       
           public ActionResult Details(string id)
        {
            var product = ProductDto.GetByGuid(id);

            if (product == null)
                return Content("Product NOT FOUND: " + id);

            string folder = Server.MapPath($"~/Images/Products/{id}/");

            var photos = Directory.Exists(folder)
                ? Directory.GetFiles(folder)
                          .Select(Path.GetFileName)
                          .Where(f => f.EndsWith(".png"))
                          .ToList()
                : new List<string>();

            ViewBag.Photos = photos;

            return View(product);
        }

        

       
       
    }

}