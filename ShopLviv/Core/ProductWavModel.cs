using Grpc.Core;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopLviv.Core
{
   
    public class BasketItem
    {
        // Унікальний ідентифікатор позиції (як crypto.randomUUID() в JS)
        public Guid Id { get; set; }

        // Guid продукту
        public string ProductGuid { get; set; }

        // Назва продукту
        public string Name { get; set; }

        // Ціна
        public int Price { get; set; }

        // Розмір
        public string Size { get; set; }

        // Кількість
        public int Count { get; set; }
    }


    public class ProductsRoot
    {
        public List<ProductDto> Offer { get; set; }
    }

    public class SizeToggleDto
    {
        public string Guid { get; set; }
        public string Size { get; set; }
        public bool Value { get; set; }
    }
    public class ProductSize 
    {
        public bool XS { get; set; } = true;
        public bool S { get; set; } = true;
        public bool M { get; set; } = true;
        public bool L { get; set; } = true;
        public bool XL { get; set; } = true;
    }


    public class ProductDto
    {
        public string Guid { get; set; }
        public string Name { get; set; }
        public string CategoryId { get; set; }

        public string CategoryName { get; set; }
        public int Price { get; set; }
        public WavModelParam Wav { get; set; }

        public ProductSize Sizes { get; set; }

        public static IEnumerable<ProductDto> RandomItems(int count = 4)
        {
            string filePath = System.Web.Hosting.HostingEnvironment.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // --- Збираємо категорії в словник id => name
            var categoryDict = new Dictionary<string, string>();
            try
            {
                var categories = raw.yml_catalog.shop.categories.category;
                foreach (var cat in categories)
                {
                    string id = cat["@id"]?.ToString();
                    string name = cat["#cdata-section"]?.ToString() ?? cat.name?.ToString() ?? "Не вказано";
                    if (!string.IsNullOrEmpty(id) && !categoryDict.ContainsKey(id))
                        categoryDict[id] = name;
                }
            }
            catch
            {
                // якщо немає категорій — словник залишиться пустим
            }

            // --- Збираємо товари з ціною > 0
            var products = new List<ProductDto>();
            var offers = raw.yml_catalog.shop.offers.offer;

            foreach (var item in offers)
            {
                // парсимо ціну без падіння при null/рядку
                int price = 0;
                try
                {
                    var priceToken = item.price;
                    if (priceToken != null)
                        int.TryParse(priceToken.ToString(), out price);
                }
                catch { price = 0; }

                if (price <= 0)
                    continue;

                string categoryId = item.categoryId?.ToString();
                string categoryName = "Не вказано";
                if (!string.IsNullOrEmpty(categoryId) && categoryDict.ContainsKey(categoryId))
                    categoryName = categoryDict[categoryId];

                products.Add(new ProductDto
                {
                    Guid = item.guid?.ToString(),
                    Name = item.name?.ToString(),
                    CategoryId = categoryId,
                    CategoryName = categoryName,
                    Price = price,
                    Wav = new WavModelParam
                    {
                        Param = item.wav?.Param?.ToString(),
                        Height = item.wav?.Height?.ToString(),
                        Size = item.wav?.Size?.ToString()
                    },
                    Sizes = new ProductSize
                    {
                        XS = item.sizes?.XS != "false",
                        S = item.sizes?.S != "false",
                        M = item.sizes?.M != "false",
                        L = item.sizes?.L != "false",
                        XL = item.sizes?.XL != "false"
                    }

                });
            }

            // Якщо немає жодного товару з ціною > 0 — повертаємо порожній список
            if (!products.Any())
                return new List<ProductDto>();

            // Перемішуємо та беремо потрібну кількість
            var random = new Random();
            var randomProducts = products
                .OrderBy(x => random.Next())
                .Take(count)
                .ToList();

            // Якщо менше ніж потрібно — добираємо дублюванням останнього елемента
            while (randomProducts.Count < count)
            {
                randomProducts.Add(randomProducts.Last());
            }

            return randomProducts;
        }

        public static ProductDto GetByGuid(string guid)
        {
            string filePath = System.Web.Hosting.HostingEnvironment.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // --- Категорії (id -> name)
            var categoryDict = new Dictionary<string, string>();
            try
            {
                var categories = raw.yml_catalog.shop.categories.category;
                foreach (var cat in categories)
                {
                    string id = cat["@id"]?.ToString();
                    string name = cat["#cdata-section"]?.ToString() ?? "Не вказано";
                    if (!string.IsNullOrEmpty(id) && !categoryDict.ContainsKey(id))
                        categoryDict[id] = name;
                }
            }
            catch { }

            // --- Шукаємо товар по guid
            var offers = raw.yml_catalog.shop.offers.offer;

            foreach (var item in offers)
            {
                if (item.guid?.ToString() != guid)
                    continue;

                // парсимо ціну
                int price = 0;
                int.TryParse(item.price?.ToString(), out price);

                string categoryId = item.categoryId?.ToString();
                string categoryName = categoryDict.ContainsKey(categoryId) ? categoryDict[categoryId] : "Не вказано";

                return new ProductDto
                {
                    Guid = item.guid?.ToString(),
                    Name = item.name?.ToString(),
                    CategoryId = categoryId,
                    CategoryName = categoryName,
                    Price = price,
                    Wav = new WavModelParam
                    {
                        Param = item.wav?.Param?.ToString(),
                        Height = item.wav?.Height?.ToString(),
                        Size = item.wav?.Size?.ToString()
                    },
                    Sizes = new ProductSize
                    {
                        XS = item.sizes?.XS != "false",
                        S = item.sizes?.S != "false",
                        M = item.sizes?.M != "false",
                        L = item.sizes?.L != "false",
                        XL = item.sizes?.XL != "false"
                    }
                };
            }

            // якщо товар не знайдено
            return null;
        }

        public static IEnumerable<ProductDto> GetProductsByCategory(string categoryId)
        {
            string filePath = System.Web.Hosting.HostingEnvironment.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // -------- 1. Категорії (id -> name) --------
            var categoryDict = new Dictionary<string, string>();
            try
            {
                var categories = raw.yml_catalog.shop.categories.category;
                foreach (var cat in categories)
                {
                    string id = cat["@id"]?.ToString();
                    string name = cat["#cdata-section"]?.ToString()
                                ?? cat.name?.ToString()
                                ?? "Не вказано";

                    if (!string.IsNullOrEmpty(id) && !categoryDict.ContainsKey(id))
                        categoryDict[id] = name;
                }
            }
            catch { }

            // -------- 2. Товари --------
            var products = new List<ProductDto>();
            var offers = raw.yml_catalog.shop.offers.offer;

            foreach (var item in offers)
            {
                // фільтр по категорії
                string itemCatId = item.categoryId?.ToString();
                if (itemCatId != categoryId)
                    continue;

                // парсимо ціну
                int price = 0;
                try
                {
                    var priceToken = item.price;
                    if (priceToken != null)
                        int.TryParse(priceToken.ToString(), out price);
                }
                catch { price = 0; }

                // беремо назву категорії
                string categoryName = categoryDict.ContainsKey(itemCatId)
                    ? categoryDict[itemCatId]
                    : "Не вказано";

                if (price != 0)
                {
                    products.Add(new ProductDto
                    {
                        Guid = item.guid?.ToString(),
                        Name = item.name?.ToString(),
                        CategoryId = itemCatId,
                        CategoryName = categoryName,
                        Price = price,
                        Wav = new WavModelParam
                        {
                            Param = item.wav?.Param?.ToString(),
                            Height = item.wav?.Height?.ToString(),
                            Size = item.wav?.Size?.ToString()
                        },
                        Sizes = new ProductSize
                        {
                            XS = item.sizes?.XS != "false",
                            S = item.sizes?.S != "false",
                            M = item.sizes?.M != "false",
                            L = item.sizes?.L != "false",
                            XL = item.sizes?.XL != "false"
                        }
                    });
                }
            }

            return products;
        }


    }

    public class WavModelParam
    {
        public string Param { get; set; }
        public string Height { get; set; }
        public string Size { get; set; }
    }
}