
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
    

    public class HomeController : Controller
    {
        private static readonly string telegramApiToken = "7866839804:AAFxz52Vk28HsLb8kWuXx1w6tY2BTsuhmgo";
        private static readonly string telegramChatId = "-4630385897";

        public HomeController() {

            

        }

        
        public ActionResult Index()
        {
            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // Категорії
            var categoryList = new List<CategoryInfo>();
            var categoryMap = new Dictionary<string, string>();

            foreach (var cat in raw.yml_catalog.shop.categories.category)
            {
                string id = cat["@id"];
                string name = cat["#cdata-section"];
                string parentId = cat["@parentId"] != null ? (string)cat["@parentId"] : null;

                categoryMap[id] = name;
                categoryList.Add(new CategoryInfo
                {
                    Id = id,
                    Name = name,
                    ParentId = parentId
                });
            }

            CategoryTree ct = new CategoryTree();
            // Категорії як дерево
            var categoryTree = ct.BuildCategoryTree(categoryList);


            ViewData["CategoryTree"] = categoryTree;

            // Товари
            var offers = raw.yml_catalog.shop.offers.offer;
            var products = new List<ProductModel>();

            foreach (var item in offers)
            {
                if (item["@available"] == "true" && Convert.ToDecimal(item.price) > 0)
                {
                    string prodCatId = item.categoryId;

                    products.Add(new ProductModel
                    {
                        Id = item["@id"],
                        Name = item.name["#cdata-section"],
                        Price = item.price,
                        CategoryId = prodCatId,
                        CategoryName = categoryMap.ContainsKey(prodCatId) ? categoryMap[prodCatId] : "Невідома категорія",
                        Url = item.url,
                        Image = item.picture != null && item.picture.Count > 0
                            ? item.picture[0]["#cdata-section"]
                            : "",
                        Available = true
                    });
                }

            }

            var latestProducts = products
    .OrderBy(p => Guid.NewGuid()) // випадковий порядок
    .Take(12)
    .ToList();
            ViewData["LatestProducts"] = latestProducts;


            string blogJsonPath = Server.MapPath("~/Data/blog.json");
            List<BlogModel> blogs = new List<BlogModel>();



            if (System.IO.File.Exists(blogJsonPath))
            {
                var jsonData = System.IO.File.ReadAllText(blogJsonPath);
                blogs = JsonConvert.DeserializeObject<List<BlogModel>>(jsonData) ?? new List<BlogModel>();
            }

            ViewData["Blog"] = blogs.Take(3);

            return View();
        }
        
        

        //public ActionResult DownloadImages()
        //{
        //        string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "products.json");

        //        string jsonContent = System.IO.File.ReadAllText(filePath);

        //    JObject json = JObject.Parse(jsonContent);
        //    var offers = json["yml_catalog"]?["shop"]?["offers"]?["offer"];

        //    string errorLogPath = Server.MapPath("~/Data/errors.txt");
        //    System.IO.File.AppendAllText(errorLogPath, $"Всього {offers.Count()} товарів {Environment.NewLine}");

        //    int errorCount = 0; // перед foreach по offers
        //    int notImageCount = 0;

        //    foreach (var offer in offers)
        //    {
        //        string id = offer["@id"]?.ToString();
        //        if (string.IsNullOrEmpty(id)) continue;

        //        var pictures = offer["picture"];
        //        if (pictures == null) continue;

        //        string folderPath = Server.MapPath($"~/Images/Product/{id}/");
        //        Directory.CreateDirectory(folderPath);

        //        // Лог кількості фото (універсально)
        //        int photoCount = pictures is JArray ? pictures.Count() : 1;
        //        errorLogPath = Server.MapPath("~/Data/errors.txt");
        //        System.IO.File.AppendAllText(errorLogPath, $"Товар {id} - фото {photoCount}{Environment.NewLine}");

        //        int index = 1;

        //        // ✅ Варіант 1: кілька фото (масив)
        //        if (pictures is JArray pictureArray)
        //        {
        //            foreach (var pic in pictureArray)
        //            {
        //                TryDownload(pic, folderPath, id, index++, ref notImageCount, ref errorCount, errorLogPath);
        //            }
        //        }
        //        // ✅ Варіант 2: одне фото
        //        else
        //        {
        //            TryDownload(pictures, folderPath, id, index++, ref notImageCount, ref errorCount, errorLogPath);
        //        }

        //    }

        //    Console.WriteLine($"Загальна кількість помилок: {errorCount}");


        //    return RedirectToAction("Index", "Home");
        //}

        //void TryDownload(JToken pic, string folderPath, string id, int index, ref int notImageCount, ref int errorCount, string logPath)
        //{
        //    string url = null;

        //    if (pic is JObject && pic["#cdata-section"] != null)
        //        url = pic["#cdata-section"]?.ToString();
        //    else if (pic is JValue)
        //        url = pic.ToString();

        //    if (string.IsNullOrWhiteSpace(url)) return;

        //    string fileName = Path.Combine(folderPath, $"{index}.jpg");

        //    try
        //    {
        //        using (WebClient client = new WebClient())
        //        {
        //            client.DownloadFile(url, fileName);
        //            // опційно: лог успішного завантаження
        //            // System.IO.File.AppendAllText(logPath, $"✅ Завантажено ID={id}, фото {index}{Environment.NewLine}");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        notImageCount++;
        //        System.IO.File.AppendAllText(logPath, $"❌ Немає зображення #{notImageCount} для ID={id} (url: {url}){Environment.NewLine}");
        //    }
        //}



        public ActionResult About()
        {
            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // Категорії
            var categoryList = new List<CategoryInfo>();
            var categoryMap = new Dictionary<string, string>();

            foreach (var cat in raw.yml_catalog.shop.categories.category)
            {
                string id = cat["@id"];
                string name = cat["#cdata-section"];
                string parentId = cat["@parentId"] != null ? (string)cat["@parentId"] : null;

                categoryMap[id] = name;
                categoryList.Add(new CategoryInfo
                {
                    Id = id,
                    Name = name,
                    ParentId = parentId
                });
            }

            CategoryTree ct = new CategoryTree();
            // Категорії як дерево
            var categoryTree = ct.BuildCategoryTree(categoryList);


            ViewData["CategoryTree"] = categoryTree;

            

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }

        public ActionResult Delivery()
        {
            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // Категорії
            var categoryList = new List<CategoryInfo>();
            var categoryMap = new Dictionary<string, string>();

            foreach (var cat in raw.yml_catalog.shop.categories.category)
            {
                string id = cat["@id"];
                string name = cat["#cdata-section"];
                string parentId = cat["@parentId"] != null ? (string)cat["@parentId"] : null;

                categoryMap[id] = name;
                categoryList.Add(new CategoryInfo
                {
                    Id = id,
                    Name = name,
                    ParentId = parentId
                });
            }

            CategoryTree ct = new CategoryTree();
            // Категорії як дерево
            var categoryTree = ct.BuildCategoryTree(categoryList);


            ViewData["CategoryTree"] = categoryTree;

            return View();
        }



        [HttpPost]
        public ActionResult SendOrder(string phone)
        {
            string userIp = Request.ServerVariables["HTTP_X_FORWARDED_FOR"] ?? Request.UserHostAddress;
            string locationPart = GeoHelper.GetLocationByIP(userIp);

            string messageSend = $"💬 Консультація\n📞 Телефон: {phone}{locationPart}";
            _ = SendMessageToTelegram(messageSend);

            TempData["SuccessMessage"] = "Наш 🧑‍💼 менеджер Вам зателефонує найблищим часом! 🤝";
            return Redirect(Request.UrlReferrer?.ToString() ?? "/");
        }


        private static async Task SendMessageToTelegram(string message)
        {
            using (var httpClient = new HttpClient())
            {
                var url = $"https://api.telegram.org/bot{telegramApiToken}/sendMessage";
                var data = new FormUrlEncodedContent(new[]
                {
                new KeyValuePair<string, string>("chat_id", telegramChatId),
                new KeyValuePair<string, string>("text", message)
            });

                await httpClient.PostAsync(url, data);
            }
        }
    }
}