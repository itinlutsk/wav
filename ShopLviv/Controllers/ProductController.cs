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
        private static readonly string telegramApiToken = "7866839804:AAFxz52Vk28HsLb8kWuXx1w6tY2BTsuhmgo";
        private static readonly string telegramChatId = "-4630385897";

        string ExtractCData(JToken token)
        {
            if (token == null) return string.Empty;

            return token.Type == JTokenType.Object
                ? token["#cdata-section"]?.ToString() ?? string.Empty
                : token.ToString();
        }
        public ActionResult Details(string str)
        {
            str = str.TrimEnd('/');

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
            var categoryTree = ct.BuildCategoryTree(categoryList);
            ViewData["CategoryTree"] = categoryTree;

            var offers = raw.yml_catalog.shop.offers.offer;

            var found = ((IEnumerable<dynamic>)offers)
                .FirstOrDefault(o =>
                    o.url != null &&
                    o.url.ToString().Replace("https://agrolviv.com/goods/", "").TrimEnd('/') == str
                );

            if (found == null)
            {
                return HttpNotFound("Товар не знайдено.");
            }

            var model = new ProductModel
            {
                Id = found["@id"],
                Name = ExtractCData(found["name"]),

                Vendor = ExtractCData(found["vendor"]),

                Price = found["price"],
                CategoryId = found["categoryId"],
                Url = found["url"],
                Discount = found["discount"],
                Top = found["top"],
                New = found["new"],

                Available = found["@available"]?.ToString().ToLower() == "true",

                Description = ExtractCData(found["description"]),

                Params = new List<ParamModel>()
            };




            // Параметри
            if (found.param != null)
            {
                if (found.param is JObject)
                {
                    string rawText = found.param["#text"]?.ToString();

                    if (!string.IsNullOrEmpty(rawText) && rawText.TrimStart().StartsWith("["))
                    {
                        var parsedValues = JsonConvert.DeserializeObject<List<ParamModel>>(rawText);
                        model.Params.AddRange(parsedValues);
                    }
                    else
                    {
                        model.Params.Add(new ParamModel
                        {
                          
                            Value = rawText
                        });
                    }
                }
                else if (found.param is JArray)
                {
                    foreach (var p in found.param)
                    {
                        string rawText = p["#text"]?.ToString();

                        if (!string.IsNullOrEmpty(rawText) && rawText.TrimStart().StartsWith("["))
                        {
                            var parsedValues = JsonConvert.DeserializeObject<List<ParamModel>>(rawText);
                            model.Params.AddRange(parsedValues);
                        }
                        else
                        {
                            model.Params.Add(new ParamModel
                            {
                               
                                Value = rawText
                            });
                        }
                    }
                }
            }



            // Фото
            string folderPath = Server.MapPath($"~/Images/Product/{model.Id}/");
            if (Directory.Exists(folderPath))
            {
                model.Images = Directory.GetFiles(folderPath)
                    .Select(Path.GetFileName)
                    .Select(f => $"/Images/Product/{model.Id}/{f}")
                    .ToList();
            }

            #region Схожі товари

            var similarOffers = ((IEnumerable<dynamic>)offers)
                .Where(o => o["@id"] != model.Id && o.categoryId == model.CategoryId)
                .Take(5)
                .ToList();

            if (similarOffers.Count < 5)
            {
                int needed = 5 - similarOffers.Count;
                var others = ((IEnumerable<dynamic>)offers)
                    .Where(o => o["@id"] != model.Id && o.categoryId != model.CategoryId)
                    .Take(needed);

                similarOffers.AddRange(others);
            }

            var similarProducts = new List<ProductModel>();
            foreach (var o in similarOffers)
            {
                similarProducts.Add(new ProductModel
                {
                    Id = o["@id"],
                    Name = found.name["#cdata-section"]?.ToString(),
                    Price = o.price,
                    Url = o.url,
                    Discount = o.discount,
                    Top = o.top,
                    New = o.@new,
                    Available = o["@available"]?.ToString().ToLower() == "true"
                });
            }

            ViewData["SimilarProducts"] = similarProducts;

            #endregion

            ViewBag.Title = $"{model.Name} – купити за {model.Price} грн | Агротехніка Львів";
            ViewBag.MetaDescription = !string.IsNullOrEmpty(model.Description)
                ? Regex.Replace(model.Description, "<.*?>", "").Truncate(160)
                : $"Купити {model.Name} в магазині Агротехніка Львів. Наявність, ціна, доставка по Україні.";


            return View(model);
        }

        [HttpPost]
        public ActionResult SendOrder(int id, string phone)
        {
            string filePath = Server.MapPath("~/Data/products.json");
            if (!System.IO.File.Exists(filePath))
            {
                TempData["SuccessMessage"] = "Товар не знайдено.";
                return Redirect(Request.UrlReferrer?.ToString() ?? "/");
            }

            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);
            var offers = raw.yml_catalog.shop.offers.offer;

            var found = ((IEnumerable<dynamic>)offers)
                .FirstOrDefault(z=> z["@id"].ToString() == id.ToString());

            if (found == null)
            {
                TempData["SuccessMessage"] = "Товар не знайдено.";
                return Redirect(Request.UrlReferrer?.ToString() ?? "/");
            }

            string productName = found["name"]["#cdata-section"];
            decimal parsedPrice;
            decimal price = decimal.TryParse(found.price?.ToString(), out parsedPrice) ? parsedPrice : 0;
            int parsedDiscount;
            int discount = int.TryParse(found.discount?.ToString(), out parsedDiscount) ? parsedDiscount : 0;
            decimal finalPrice = discount > 0 ? price * (100 - discount) / 100 : price;
            string url = found.url?.ToString() ?? "";

            string message =
                $"🛒 Нова заявка!\n" +
                $"📞 Телефон: {phone}\n\n" +
                $"📦 Товар: {productName}\n" +
                $"💰 Ціна: {finalPrice:N0} грн {(discount > 0 ? $"(знижка {discount}%)" : "")}\n" +
                $"🔗 Посилання: {url}";

            _ = SendMessageToTelegram(message);

            TempData["SuccessMessage"] = "Ваше замовлення прийнято! Наш менеджер зв’яжеться з Вами.";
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