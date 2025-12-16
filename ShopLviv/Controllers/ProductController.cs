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
    public class ProductController : BaseController
    {

        private readonly NovaPoshtaService _npService = new NovaPoshtaService("75584b06d658b370093167b9bed142a0");

        public ProductController()
        {
            ViewBag.Categories = CategoryInfo.LoadCategory();
        }

        public async Task<ActionResult> Cities(string term)
        {
            var cities = await _npService.GetCitiesAsync(term);
            return Json(cities, JsonRequestBehavior.AllowGet);
        }

        public async Task<ActionResult> Warehouses(string cityRef)
        {
            var warehouses = await _npService.GetWarehousesAsync(cityRef);
            return Json(warehouses, JsonRequestBehavior.AllowGet);
        }


        public ActionResult Details(string id)
        {


            ViewBag.RandomProducts = ProductDto.RandomItems();
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();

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

       


        // GET: Basket/Remove/{id}
        public ActionResult Remove(string id)
        {
            if (string.IsNullOrEmpty(id))
                return Redirect(Request.UrlReferrer?.ToString() ?? "/"); // якщо немає реферера — на головну

            // Читаємо cookie
            var basketCookie = Request.Cookies?["basket"]?.Value;

            List<BasketItem> basketItems;
            if (string.IsNullOrEmpty(basketCookie))
            {
                basketItems = new List<BasketItem>();
            }
            else
            {
                try
                {
                    var json = Uri.UnescapeDataString(basketCookie);
                    basketItems = JsonConvert.DeserializeObject<List<BasketItem>>(json);
                }
                catch
                {
                    basketItems = new List<BasketItem>();
                }
            }

            // Видаляємо позицію за Id
            basketItems.RemoveAll(x => x.Id.ToString() == id);

            // Оновлюємо cookie
            var newCookie = JsonConvert.SerializeObject(basketItems);
            Response.Cookies.Add(new HttpCookie("basket", newCookie)
            {
                Path = "/",
                Expires = DateTime.Now.AddDays(30)
            });

            return Redirect(Request.UrlReferrer?.ToString() ?? "/"); // якщо немає реферера — на головну
        }


      
        }


    }




