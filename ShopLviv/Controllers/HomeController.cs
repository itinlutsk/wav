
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

    public class BaseController : Controller
    {
        protected List<BasketItem> GetBasketFromCookie()
        {
            var cookieValue = Request.Cookies?["basket"]?.Value;

            if (string.IsNullOrEmpty(cookieValue))
                return new List<BasketItem>();

            try
            {
                // Декодуємо URL-кодований JSON
                var json = Uri.UnescapeDataString(cookieValue);
                return JsonConvert.DeserializeObject<List<BasketItem>>(json) ?? new List<BasketItem>();
            }
            catch
            {
                return new List<BasketItem>();
            }
        }

        protected void SetBasketToViewBag()
        {
            ViewBag.Basket = GetBasketFromCookie();
        }
    }
    public class HomeController : BaseController
    {
        

        public HomeController() 
        {
            ViewBag.Categories = CategoryInfo.LoadCategory();

            
        }
      
        public ActionResult Index()
        {
            ViewBag.RandomProducts = ProductDto.RandomItems();
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();


            return View();     
        }

        [Route("Delivery")]
        public ActionResult Delivery()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }

        [Route("Contacts")]
        public ActionResult Contacts()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }

        
        [Route("Returns")]
        public ActionResult Povernennia()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }

        [Route("Policy")]
        public ActionResult PrivacyPolicy()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }

        [Route("Cookies")]
        public ActionResult Cookies()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }
        [Route("Payment")]
        public ActionResult PaymentsSecurity()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }
        [Route("Shipping")] 
        public ActionResult Info()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }

        [Route("Terms")]
        public ActionResult Terms()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }
        

        public ActionResult Cart()
        {
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();
            return View();
        }

        public ActionResult CheckBasket()
        {
            // читаємо cookie "basket"
            var basketCookie = Request.Cookies["basket"]?.Value;

            if (string.IsNullOrEmpty(basketCookie))
            {
                return Content("Кошик порожній");
            }

            // повертаємо вміст cookie просто текстом
            return Content(basketCookie, "application/json");
        }


        public ActionResult Category()
        {
            ViewBag.Display = 2;

            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // Збираємо всі категорії
            var allCategories = new List<CategoryInfo>();
            foreach (var cat in raw.yml_catalog.shop.categories.category)
            {
                string id = cat["@id"];
                string name = cat["#cdata-section"];
                string parentId = cat["@parentId"] != null ? cat["@parentId"].ToString() : null;

                allCategories.Add(new CategoryInfo
                {
                    Id = id,
                    Name = name,
                    ParentId = parentId
                });
            }
            allCategories.Reverse();
            // Словник для швидкого доступу
            var categoryDict = allCategories.ToDictionary(c => c.Id, c => c);

            // Побудова: повна назва = Батько / Дитина
            foreach (var cat in allCategories)
            {
                if (!string.IsNullOrEmpty(cat.ParentId) && categoryDict.ContainsKey(cat.ParentId))
                {
                    cat.FullName = $"{categoryDict[cat.ParentId].Name} / {cat.Name}";
                }
                else
                {
                    cat.FullName = cat.Name;
                }
            }

            // Сортування:
            var sortedCategories = allCategories
                .OrderBy(c => c.FullName)
                .ToList();

            return View(sortedCategories);
        }




    }
}