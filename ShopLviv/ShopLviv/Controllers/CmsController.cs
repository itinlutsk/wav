using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ShopLviv.Core;
using System.IO;
using System.Net;
using System.Xml;
using Newtonsoft.Json.Linq;
using System.Text;

namespace ShopLviv.Controllers
{
    public class CmsController : Controller
    {
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (Session["User"] == null)
            {
                filterContext.Result = RedirectToAction("Login", "Account");
                return;
            }
            base.OnActionExecuting(filterContext);
        }


        // GET: Cms
        public ActionResult Index(int page = 1, string categoryId = "")
        {
            ViewBag.Display = 1;

            int pageSize = 20;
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

            ViewBag.Categories = sortedCategories;

            // Товари
            var offers = raw.yml_catalog.shop.offers.offer;
            var products = new List<ProductModel>();

            foreach (var item in offers)
            {
                string prodCatId = item.categoryId;

                products.Add(new ProductModel
                {
                    Id = item["@id"],
                    Name = item.name["#cdata-section"],
                    Price = item.price,
                    CategoryId = prodCatId,
                    CategoryName = "",
                    Url = item.url,
                    Discount = item.discount,
                    Top = item.top,
                    New = item.@new,
                    
                    Available = item["@available"] == "true"
                });
            }

            products.Reverse();

            // Фільтр
            if (!string.IsNullOrEmpty(categoryId))
            {
                products = products.Where(p => p.CategoryId == categoryId).ToList();
            }

            // Пагінація
            int totalItems = products.Count;
            var pagedProducts = products
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
           
            ViewBag.SelectedCategoryId = categoryId;

            return View(pagedProducts);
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

        [HttpGet]
        public ActionResult EditCategory(string id)
        {
            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            var categoryList = new List<CategoryInfo>();
            CategoryInfo categoryToEdit = null;

            foreach (var cat in raw.yml_catalog.shop.categories.category)
            {
                string catId = cat["@id"];
                string name = cat["#cdata-section"];
                string parentId = cat["@parentId"] != null ? cat["@parentId"].ToString() : null;

                var category = new CategoryInfo
                {
                    Id = catId,
                    Name = name,
                    ParentId = parentId
                };

                if (catId == id)
                    categoryToEdit = category;

                categoryList.Add(category);
            }

            // Тільки батьківські категорії (крім себе)
            ViewBag.Categories = categoryList
                .Where(c => string.IsNullOrEmpty(c.ParentId) && c.Id != id)
                .OrderBy(c => c.Name)
                .ToList();

            return View(categoryToEdit);
        }
       
        [HttpPost]
        public ActionResult EditCategory(CategoryInfo model)
        {
            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // Приводимо категорії до JArray для зручності роботи
            var categoryArray = ((JArray)raw.yml_catalog.shop.categories.category).Cast<JObject>();

            // Знаходимо категорію по ID
            var categoryToUpdate = categoryArray.FirstOrDefault(c => (string)c["@id"] == model.Id);
            if (categoryToUpdate != null)
            {
                // Оновлюємо назву
                categoryToUpdate["#cdata-section"] = model.Name;

                // Оновлюємо або видаляємо parentId
                if (string.IsNullOrEmpty(model.ParentId))
                {
                    categoryToUpdate.Remove("@parentId"); // видаляємо ключ
                }
                else
                {
                    categoryToUpdate["@parentId"] = model.ParentId;
                }

                // Зберігаємо файл
                string updatedJson = JsonConvert.SerializeObject(raw, Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(filePath, updatedJson, Encoding.UTF8);

                TempData["Success"] = "Категорію успішно оновлено!";
            }
            else
            {
                TempData["Error"] = "Категорію не знайдено!";
            }

            return RedirectToAction("Category");
        }

        [HttpPost]
        public ActionResult AddCategory(string name, string parentId)
        {
            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // Отримуємо існуючі категорії
            var categories = raw.yml_catalog.shop.categories.category;

            // Знаходимо максимальний ID
            long maxId = 0;
            foreach (var cat in categories)
            {
                long id;
                if (long.TryParse((string)cat["@id"], out id) && id > maxId)
                    maxId = id;
            }

            // Генеруємо новий ID
            long newId = maxId + 1;

            // Створюємо нову категорію
            var newCategory = new JObject
            {
                ["@id"] = newId.ToString(),
                ["#cdata-section"] = name
            };

            if (!string.IsNullOrEmpty(parentId))
                newCategory["@parentId"] = parentId;

            // Додаємо до масиву категорій
            if (categories is JArray array)
            {
                array.Add(newCategory);
            }
            else
            {
                // Якщо тільки одна категорія — перетворюємо в масив
                var temp = new JArray();
                temp.Add(categories);
                temp.Add(newCategory);
                raw.yml_catalog.shop.categories["category"] = temp;
            }

            // Зберігаємо зміни в JSON
            string updatedJson = JsonConvert.SerializeObject(raw, Newtonsoft.Json.Formatting.Indented);
            System.IO.File.WriteAllText(filePath, updatedJson);

            TempData["Success"] = "Категорія успішно додана!";
            return RedirectToAction("Category");
        }

        public ActionResult DeleteCategory(string id)
        {
            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            var offersArray = ((JArray)raw.yml_catalog.shop.offers.offer).Cast<JObject>();
            var categoriesArray = ((JArray)raw.yml_catalog.shop.categories.category).Cast<JObject>();

            // Перевірка: чи категорія використовується в товарах
            bool hasProducts = offersArray.Any(p => (string)p["categoryId"] == id);

            // Перевірка: чи вона є батьківською
            bool isParent = categoriesArray.Any(c => c["@parentId"] != null && (string)c["@parentId"] == id);

            if (hasProducts || isParent)
            {
                TempData["Error"] = "Неможливо видалити категорію. Вона або містить товари, або має підкатегорії.";
                return RedirectToAction("Category");
            }

            // 🧠 Видаляємо з оригінального JArray
            var originalCategoryList = (JArray)raw.yml_catalog.shop.categories.category;
            var toDelete = originalCategoryList
                .FirstOrDefault(c => (string)c["@id"] == id);

            if (toDelete != null)
            {
                originalCategoryList.Remove(toDelete);
                string updatedJson = JsonConvert.SerializeObject(raw, Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(filePath, updatedJson, Encoding.UTF8);

                TempData["Success"] = "Категорію успішно видалено!";
            }

            return RedirectToAction("Category");
        }

        public ActionResult GetProducts()
        {
            string filePath = Server.MapPath("~/Data/products.json");

            if (!System.IO.File.Exists(filePath))
            {
                return Json(new { data = new object[] { } }, JsonRequestBehavior.AllowGet);
            }

            try
            {
                string json = System.IO.File.ReadAllText(filePath);

                // Десеріалізуємо, шукаємо список продуктів
                dynamic jsonData = JsonConvert.DeserializeObject(json);

                // Тут залежить від структури. Наприклад, якщо:
                // { "export": { "products": { "product": [ ... ] } } }
                var productList = jsonData.export.products.product;

                //return Json(new { data = productList }, JsonRequestBehavior.AllowGet);
                return RedirectToAction("zozo");
            }
            catch
            {
                //return Json(new { data = new object[] { } }, JsonRequestBehavior.AllowGet);
                return RedirectToAction("zozo-zozo");
            }
        }

        public ActionResult UpdateTop(int id)
        {
            string filePath = Server.MapPath("~/Data/products.json");

            if (!System.IO.File.Exists(filePath))
            {
                TempData["Error"] = "Файл не знайдено.";
                return Redirect(Request.UrlReferrer.ToString());
            }

            string jsonContent = System.IO.File.ReadAllText(filePath);
            JObject json = JObject.Parse(jsonContent);

            var offers = json["yml_catalog"]?["shop"]?["offers"]?["offer"];

            bool updated = false;

            if (offers is JArray offerArray)
            {
                foreach (JObject offer in offerArray)
                {
                    string offerId = offer["@id"]?.ToString();
                    if (offerId == id.ToString())
                    {
                        bool currentNew = offer.Property("top")?.Value.Value<bool>() ?? false;
                        offer["top"] = !currentNew;
                        updated = true;
                        break;
                    }
                }
            }
            else if (offers is JObject singleOffer)
            {
                string offerId = singleOffer["@id"]?.ToString();
                if (offerId == id.ToString())
                {
                    bool currentNew = singleOffer.Property("top")?.Value.Value<bool>() ?? false;
                    singleOffer["new"] = !currentNew;
                    updated = true;
                }
            }

            if (updated)
            {
                string updatedJson = JsonConvert.SerializeObject(json, Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(filePath, updatedJson);
                TempData["Message"] = $"Оновлено new для товару ID={id}";
            }
            else
            {
                TempData["Error"] = $"Товар з ID={id} не знайдено.";
            }

            return Redirect(Request.UrlReferrer?.ToString() ?? "/");
        }

        public ActionResult UpdateNew(int id)
        {
            string filePath = Server.MapPath("~/Data/products.json");

            if (!System.IO.File.Exists(filePath))
            {
                TempData["Error"] = "Файл не знайдено.";
                return Redirect(Request.UrlReferrer.ToString());
            }

            string jsonContent = System.IO.File.ReadAllText(filePath);
            JObject json = JObject.Parse(jsonContent);

            var offers = json["yml_catalog"]?["shop"]?["offers"]?["offer"];

            bool updated = false;

            if (offers is JArray offerArray)
            {
                foreach (JObject offer in offerArray)
                {
                    string offerId = offer["@id"]?.ToString();
                    if (offerId == id.ToString())
                    {
                        bool currentNew = offer.Property("new")?.Value.Value<bool>() ?? false;
                        offer["new"] = !currentNew;
                        updated = true;
                        break;
                    }
                }
            }
            else if (offers is JObject singleOffer)
            {
                string offerId = singleOffer["@id"]?.ToString();
                if (offerId == id.ToString())
                {
                    bool currentNew = singleOffer.Property("new")?.Value.Value<bool>() ?? false;
                    singleOffer["new"] = !currentNew;
                    updated = true;
                }
            }

            if (updated)
            {
                string updatedJson = JsonConvert.SerializeObject(json, Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(filePath, updatedJson);
                TempData["Message"] = $"Оновлено new для товару ID={id}";
            }
            else
            {
                TempData["Error"] = $"Товар з ID={id} не знайдено.";
            }

            return Redirect(Request.UrlReferrer?.ToString() ?? "/");
        }

        public ActionResult UpdateAvailable(int id)
        {
            string filePath = Server.MapPath("~/Data/products.json");

            if (!System.IO.File.Exists(filePath))
            {
                TempData["Error"] = "Файл не знайдено.";
                return Redirect(Request.UrlReferrer?.ToString() ?? "/");
            }

            string jsonContent = System.IO.File.ReadAllText(filePath);
            JObject json = JObject.Parse(jsonContent);

            var offers = json["yml_catalog"]?["shop"]?["offers"]?["offer"];
            bool updated = false;

            if (offers is JArray offerArray)
            {
                foreach (JObject offer in offerArray)
                {
                    if ((string)offer["@id"] == id.ToString())
                    {
                        bool current = offer.Property("@available")?.Value.Value<bool>() ?? false;
                        offer["@available"] = !current;
                        updated = true;
                        break;
                    }
                }
            }
            else if (offers is JObject singleOffer)
            {
                if ((string)singleOffer["@id"] == id.ToString())
                {
                    bool current = singleOffer.Property("@available")?.Value.Value<bool>() ?? false;
                    singleOffer["@available"] = !current;
                    updated = true;
                }
            }

            if (updated)
            {
                string updatedJson = JsonConvert.SerializeObject(json, Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(filePath, updatedJson);
                TempData["Message"] = $"Оновлено доступність для товару ID={id}";
            }
            else
            {
                TempData["Error"] = $"Товар з ID={id} не знайдено.";
            }

            return Redirect(Request.UrlReferrer?.ToString() ?? "/");
        }



        public ActionResult UpdateDiscount(int id, int discount)
        {
            string filePath = Server.MapPath("~/Data/products.json");

            if (!System.IO.File.Exists(filePath))
            {
                TempData["Error"] = "Файл не знайдено.";
                return Redirect(Request.UrlReferrer.ToString());
            }

            string jsonContent = System.IO.File.ReadAllText(filePath);
            JObject json = JObject.Parse(jsonContent);

            var offers = json["yml_catalog"]?["shop"]?["offers"]?["offer"];
            bool updated = false;

            if (offers is JArray offerArray)
            {
                foreach (var offer in offerArray)
                {
                    string offerId = offer["@id"]?.ToString();
                    if (offerId == id.ToString())
                    {
                        offer["discount"] = discount;
                        updated = true;
                        break;
                    }
                }
            }
            else if (offers is JObject singleOffer)
            {
                string offerId = singleOffer["@id"]?.ToString();
                if (offerId == id.ToString())
                {
                    singleOffer["discount"] = discount;
                    updated = true;
                }
            }

            if (updated)
            {
                string updatedJson = JsonConvert.SerializeObject(json, Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(filePath, updatedJson);
                TempData["Message"] = $"Знижку для товару ID={id} оновлено на {discount}%";
            }
            else
            {
                TempData["Error"] = $"Товар з ID={id} не знайдено.";
            }

            return Redirect(Request.UrlReferrer.ToString());
        }



        public ActionResult ReadXml()
        {
            string url = "https://agrolviv.com/xml-export/8db4709d23dcfe2f6757504a9ad9cfda/";

            try
            {
                string xmlContent;
                using (WebClient client = new WebClient())
                {
                    client.Encoding = System.Text.Encoding.UTF8;
                    xmlContent = client.DownloadString(url);
                }

                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xmlContent);

                string json = JsonConvert.SerializeXmlNode(doc, Newtonsoft.Json.Formatting.Indented);

                // ⬇️ Парсимо JSON
                JObject jsonObj = JObject.Parse(json);

                // ⬇️ Знаходимо всі "offer"
                var offers = jsonObj["yml_catalog"]?["shop"]?["offers"]?["offer"];
                if (offers is JArray offerArray)
                {
                    foreach (var offer in offerArray)
                    {
                        offer["new"] = false;
                        offer["discount"] = 0;
                        offer["top"] = false;
                    }
                }
                else if (offers is JObject singleOffer)
                {
                    singleOffer["new"] = false;
                    singleOffer["discount"] = 0;
                    singleOffer["top"] = false;
                }

                // 🔄 Перетворюємо назад у JSON (із доданими полями)
                string updatedJson = JsonConvert.SerializeObject(jsonObj, Newtonsoft.Json.Formatting.Indented);

                string filePath = Server.MapPath("~/Data/products.json");
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                System.IO.File.WriteAllText(filePath, updatedJson);

                TempData["Message"] = "Файл успішно збережено.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Помилка при зчитуванні або збереженні: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult AddProduct()
        {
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

            ViewBag.Categories = sortedCategories;
            return View();
        }

        [HttpPost]
        public ActionResult AddProduct(string name, string categoryId, string brand, string article, string TagifyBasic, string text, decimal price, HttpPostedFileBase[] fileMy)
        {
            string filePath = Server.MapPath("~/Data/products.json");
            var jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            var offers = ((IEnumerable<dynamic>)raw.yml_catalog.shop.offers.offer);

            // 1. Зібрати всі ID
            var usedIds = new HashSet<int>();
            foreach (var offer in offers)
            {
                if (int.TryParse((string)offer["@id"], out int existingId))
                {
                    usedIds.Add(existingId);
                }
            }

            // 2. Знайти перший вільний ID
            int newId = 1;
            while (usedIds.Contains(newId))
            {
                newId++;
            }


            // 2) Створюємо новий продукт
            dynamic newProduct = new Newtonsoft.Json.Linq.JObject();
            newProduct["url"] = $"https://agrolviv.com/goods/{newId}";
            newProduct["@id"] = newId.ToString();
            newProduct["@available"] = "false";
            newProduct["top"] = "false";
            newProduct["discount"] = 0;
            newProduct["new"] = "false";
            newProduct["currencyId"] = "UAH";
            newProduct["name"] = new Newtonsoft.Json.Linq.JObject { ["#cdata-section"] = name };
            newProduct["vendor"] = brand;
            newProduct["categoryId"] = categoryId;
            newProduct["price"] = price.ToString();
            newProduct["article"] = article.ToString();
            newProduct["description"] = new Newtonsoft.Json.Linq.JObject { ["#cdata-section"] = text };

            // 3) Параметри
            if (!string.IsNullOrWhiteSpace(TagifyBasic))
            {
                var paramList = new List<dynamic>();

                try
                {
                    var parsedArray = JsonConvert.DeserializeObject<List<ParamModel>>(TagifyBasic);

                    foreach (var param in parsedArray)
                    {
                        if (!string.IsNullOrWhiteSpace(param?.Value))
                        {
                            paramList.Add(new JObject
                            {
                                ["@name"] = "",
                                ["#text"] = param.Value
                            });
                        }
                    }

                    newProduct["param"] = new JArray(paramList);
                }
                catch
                {
                    // fallback: якщо це був не JSON, а просто рядок
                    var fallbackTags = TagifyBasic.Split(',');
                    foreach (var tag in fallbackTags)
                    {
                        var trimmed = tag.Trim();
                        if (!string.IsNullOrWhiteSpace(trimmed))
                        {
                            paramList.Add(new JObject
                            {
                                ["@name"] = "",
                                ["#text"] = trimmed
                            });
                        }
                    }

                    newProduct["param"] = new JArray(paramList);
                }

            }

            // 4) Додаємо в масив
            raw.yml_catalog.shop.offers.offer.Add(newProduct);

            // 5) Записуємо назад у products.json
            System.IO.File.WriteAllText(filePath, JsonConvert.SerializeObject(raw, Newtonsoft.Json.Formatting.Indented));

            
            // 🔥 НОВЕ: Масив файлів
            if (fileMy != null && fileMy.Length > 0)
            {
                string imagesFolder = Server.MapPath($"~/Images/Product/{newId}/");
                if (!Directory.Exists(imagesFolder))
                {
                    Directory.CreateDirectory(imagesFolder);
                }

                for (int i = 0; i < fileMy.Length; i++)
                {
                    var uploadedFile = fileMy[i];
                    if (uploadedFile != null && uploadedFile.ContentLength > 0)
                    {
                        string savePath = Path.Combine(imagesFolder, $"{i + 1}.jpg");
                        uploadedFile.SaveAs(savePath);
                    }
                }
            }


            return RedirectToAction("Index", "Cms");
        }




        
        public ActionResult DeleteProduct(string id)
        {
            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            var offers = raw.yml_catalog.shop.offers.offer;

            // Знаходимо товар за id
            var offerToRemove = ((JArray)offers).FirstOrDefault(o => o["@id"]?.ToString() == id);
            if (offerToRemove == null)
            {
                return HttpNotFound("Товар не знайдено.");
            }

     // Видаляємо з JArray
     ((JArray)offers).Remove(offerToRemove);

            // Зберігаємо JSON
            System.IO.File.WriteAllText(filePath, JsonConvert.SerializeObject(raw, Newtonsoft.Json.Formatting.Indented));

            // Видаляємо зображення
            string imagesFolder = Server.MapPath($"~/Images/Product/{id}/");
            if (Directory.Exists(imagesFolder))
            {
                Directory.Delete(imagesFolder, true);
            }

            return Redirect(Request.UrlReferrer.ToString());
        }


        [HttpGet]
        public ActionResult EditProduct(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return HttpNotFound("ID товару не вказано.");
            }

            // 1. Читаємо файл
            string filePath = Server.MapPath("~/Data/products.json");
            if (!System.IO.File.Exists(filePath))
            {
                return HttpNotFound("Файл з товарами не знайдено.");
            }

            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);


            // Збираємо всі категорії
            var allCategories = new List<CategoryInfo>();
            foreach (var cat in raw.yml_catalog.shop.categories.category)
            {
                string idF = cat["@id"];
                string name = cat["#cdata-section"];
                string parentId = cat["@parentId"] != null ? cat["@parentId"].ToString() : null;

                allCategories.Add(new CategoryInfo
                {
                    Id = idF,
                    Name = name,
                    ParentId = parentId
                });
            }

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

            ViewBag.Categories = sortedCategories;

            var offers = raw.yml_catalog.shop.offers.offer;

            // 2. Шукаємо товар по ID
            var found = ((IEnumerable<dynamic>)offers)
                .FirstOrDefault(o => o["@id"].ToString() == id);

            if (found == null)
            {
                return HttpNotFound("Товар не знайдено.");
            }

            // 3. Створюємо модель для View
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
                Article = found["article"],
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

            // 5. Повертаємо в View для редагування
            return View(model);
        }

        [HttpPost]
        public ActionResult EditProduct(ProductModel model, string TagifyBasic)
        {
            if (model == null || string.IsNullOrEmpty(model.Id))
            {
                return HttpNotFound("Некоректні дані товару.");
            }

            string filePath = Server.MapPath("~/Data/products.json");
            if (!System.IO.File.Exists(filePath))
            {
                return HttpNotFound("Файл з товарами не знайдено.");
            }

            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            var offers = raw.yml_catalog.shop.offers.offer;

            // Шукаємо товар за ID
            var found = ((IEnumerable<dynamic>)offers)
                .FirstOrDefault(o => o["@id"].ToString() == model.Id);

            if (found == null)
            {
                return HttpNotFound("Товар не знайдено для оновлення.");
            }

            // Оновлюємо основні поля
            found.name = new JObject { ["#cdata-section"] = model.Name };
            found.vendor = model.Vendor;
            found.article = model.Article;
            found.price = model.Price.ToString();
            found.categoryId = model.CategoryId;
            found.description = new JObject { ["#cdata-section"] = model.Description };

            if (!string.IsNullOrWhiteSpace(TagifyBasic))
            {
                try
                {
                    model.Params = JsonConvert.DeserializeObject<List<ParamModel>>(TagifyBasic);
                }
                catch
                {
                    model.Params = new List<ParamModel>(); // fallback
                }
            }
            else
            {
                model.Params = new List<ParamModel>(); // нічого не прийшло
            }



            // Оновлюємо характеристики (Params)
            if (model.Params != null && model.Params.Any())
            {
                var paramArray = new JArray();

                foreach (var param in model.Params)
                {
                    if (!string.IsNullOrWhiteSpace(param.Value))
                    {
                        paramArray.Add(new JObject
                        {
                            ["@name"] = "",
                            ["#text"] = param.Value
                        });
                    }
                }

                found.param = paramArray.Count == 1 ? (dynamic)paramArray[0] : paramArray;
            }
            else
            {
                found.param = null; // Якщо параметрів немає — обнулити
            }

            // Зберігаємо оновлений JSON
            string updatedJson = JsonConvert.SerializeObject(raw, Newtonsoft.Json.Formatting.Indented);
            System.IO.File.WriteAllText(filePath, updatedJson);

            TempData["success"] = "Товар успішно оновлено!";
            return RedirectToAction("Index", "Cms");
        }


        [HttpPost]
        public ActionResult DeletePhoto(int productId, int photoNumber)
        {

            string fullPath = Server.MapPath($"~/Images/Product/{productId}/{photoNumber}.jpg");

            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(Path.Combine(fullPath));
            }

            string urlReferrer = HttpContext.Request.UrlReferrer.ToString();
            return Redirect(urlReferrer);
        }

        [HttpPost]
        public ActionResult DeleteBlogPhoto(int blogId)
        {

            string fullPath = Server.MapPath($"~/Images/Blog/{blogId}.jpg");

            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(Path.Combine(fullPath));
            }

            string urlReferrer = HttpContext.Request.UrlReferrer.ToString();
            return Redirect(urlReferrer);
        }

        [HttpPost]
        public ActionResult AddPhoto(int productId, HttpPostedFileBase fileMy)
        {
            if (fileMy != null && fileMy.ContentLength > 0)
            {
                string folderPath = Server.MapPath($"~/Images/Product/{productId}/");

                // Створити папку, якщо не існує
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                // Знайти перший вільний номер (від 1 до 5)
                int photoNumber = Enumerable.Range(1, 5)
                    .FirstOrDefault(i => !System.IO.File.Exists(Path.Combine(folderPath, $"{i}.jpg")));

                // Якщо всі зайняті, можна відмовити або перезаписати
                if (photoNumber == 0)
                    return Content("Максимум 5 фото вже завантажено.");

                // Зберегти файл
                string fullPath = Path.Combine(folderPath, $"{photoNumber}.jpg");
                fileMy.SaveAs(fullPath);
            }

            return Redirect(Request.UrlReferrer?.ToString() ?? "/");
        }

        [HttpPost]
        public ActionResult AddBlogPhoto(int blogId, HttpPostedFileBase fileMy)
        {
            if (fileMy != null && fileMy.ContentLength > 0)
            {
                string folderPath = Server.MapPath($"~/Images/Blog/");

              
                // Зберегти файл
                string fullPath = Path.Combine(folderPath, $"{blogId}.jpg");
                fileMy.SaveAs(fullPath);
            }

            return Redirect(Request.UrlReferrer?.ToString() ?? "/");
        }




        [HttpGet]
        public ActionResult AddBlog()
        { 
           return View();
        }
        [HttpPost]
        [ValidateInput(false)]
        public ActionResult AddBlog(string name, string text, HttpPostedFileBase fileMy)
        {
            string blogJsonPath = Server.MapPath("~/Data/blog.json");
            List<BlogModel> blogs = new List<BlogModel>();

            // 1. Якщо файл існує – читаємо список
            if (System.IO.File.Exists(blogJsonPath))
            {
                var jsonData = System.IO.File.ReadAllText(blogJsonPath);
                blogs = JsonConvert.DeserializeObject<List<BlogModel>>(jsonData) ?? new List<BlogModel>();
            }

            // 2. Генеруємо новий ID
            int newId = blogs.Any() ? blogs.Max(b => b.id) + 1 : 1;

            // 3. Додаємо новий запис
            var newBlog = new BlogModel
            {
                id = newId,
                Title = name,
                Text = text
            };
            blogs.Add(newBlog);

            // 4. Зберігаємо оновлений список
            string updatedJson = JsonConvert.SerializeObject(blogs, Newtonsoft.Json.Formatting.Indented);
            System.IO.File.WriteAllText(blogJsonPath, updatedJson);

            // 5. Зберігаємо фото (якщо є)
            if (fileMy != null && fileMy.ContentLength > 0)
            {
                string photoFolder = Server.MapPath("~/Images/Blog/");
                if (!Directory.Exists(photoFolder))
                    Directory.CreateDirectory(photoFolder);

                string photoPath = Path.Combine(photoFolder, $"{newId}.jpg");
                fileMy.SaveAs(photoPath);
            }

            return RedirectToAction("BlogList"); // або назад, або на /Cms/BlogList
        }
        string ExtractCData(JToken token)
        {
            if (token == null) return string.Empty;

            return token.Type == JTokenType.Object
                ? token["#cdata-section"]?.ToString() ?? string.Empty
                : token.ToString();
        }

        public ActionResult BlogList()
        {
            string blogJsonPath = Server.MapPath("~/Data/blog.json");
            List<BlogModel> blogs = new List<BlogModel>();

            if (System.IO.File.Exists(blogJsonPath))
            {
                var jsonData = System.IO.File.ReadAllText(blogJsonPath);
                blogs = JsonConvert.DeserializeObject<List<BlogModel>>(jsonData) ?? new List<BlogModel>();
            }

            return View(blogs);
        }

      
        public ActionResult DeleteBlog(int id)
        {
            string blogJsonPath = Server.MapPath("~/Data/blog.json");
            List<BlogModel> blogs = new List<BlogModel>();

            // 1. Прочитати файл
            if (System.IO.File.Exists(blogJsonPath))
            {
                var jsonData = System.IO.File.ReadAllText(blogJsonPath);
                blogs = JsonConvert.DeserializeObject<List<BlogModel>>(jsonData) ?? new List<BlogModel>();
            }

            // 2. Видалити блог з колекції
            var blogToDelete = blogs.FirstOrDefault(b => b.id == id);
            if (blogToDelete != null)
            {
                blogs.Remove(blogToDelete);

                // 3. Зберегти оновлений список
                string updatedJson = JsonConvert.SerializeObject(blogs, Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(blogJsonPath, updatedJson);

                // 4. Видалити фото (якщо є)
                string photoPath = Server.MapPath($"~/Images/Blog/{id}.jpg");
                if (System.IO.File.Exists(photoPath))
                {
                    System.IO.File.Delete(photoPath);
                }
            }

            return RedirectToAction("BlogList");
        }

        [HttpGet]
        public ActionResult EditBlog(int id)
        {
            string blogJsonPath = Server.MapPath("~/Data/blog.json");
            List<BlogModel> blogs = new List<BlogModel>();

            if (System.IO.File.Exists(blogJsonPath))
            {
                var jsonData = System.IO.File.ReadAllText(blogJsonPath);
                blogs = JsonConvert.DeserializeObject<List<BlogModel>>(jsonData) ?? new List<BlogModel>();
            }

            var blog = blogs.FirstOrDefault(b => b.id == id);
            if (blog == null)
            {
                return HttpNotFound("Блог не знайдено");
            }

            return View(blog); // очікується View типу @model BlogModel
        }

        [HttpPost]
        [ValidateInput(false)]
        public ActionResult EditBlog(int id, string name, string text, HttpPostedFileBase fileMy)
        {
            string blogJsonPath = Server.MapPath("~/Data/blog.json");
            List<BlogModel> blogs = new List<BlogModel>();

            // 1. Якщо файл існує – читаємо список
            if (System.IO.File.Exists(blogJsonPath))
            {
                var jsonData = System.IO.File.ReadAllText(blogJsonPath);
                blogs = JsonConvert.DeserializeObject<List<BlogModel>>(jsonData) ?? new List<BlogModel>();
            }

            // 2. Шукаємо існуючий запис
            var blogToEdit = blogs.FirstOrDefault(b => b.id == id);
            if (blogToEdit == null)
            {
                return HttpNotFound("Блог не знайдено.");
            }

            // 3. Оновлюємо поля
            blogToEdit.Title = name;
            blogToEdit.Text = text;

            // 4. Зберігаємо оновлений список
            string updatedJson = JsonConvert.SerializeObject(blogs, Newtonsoft.Json.Formatting.Indented);
            System.IO.File.WriteAllText(blogJsonPath, updatedJson);

            // 5. Зберігаємо фото (якщо нове завантажено)
            if (fileMy != null && fileMy.ContentLength > 0)
            {
                string photoFolder = Server.MapPath("~/Images/Blog/");
                if (!Directory.Exists(photoFolder))
                    Directory.CreateDirectory(photoFolder);

                string photoPath = Path.Combine(photoFolder, $"{id}.jpg");
                fileMy.SaveAs(photoPath);
            }

            return RedirectToAction("BlogList");
        }




    }
}