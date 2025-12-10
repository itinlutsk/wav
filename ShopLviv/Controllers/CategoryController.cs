using Newtonsoft.Json;
using ShopLviv.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace ShopLviv.Controllers
{
    public class CategoryController : Controller
    {
        public CategoryController() 
        { 

        }
        public ActionResult Index(int id, int page = 1)
        {
            ViewBag.Display = 1;

            int pageSize = 16;

            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // Категорії
            var categoryList = new List<CategoryInfo>();
            var categoryMap = new Dictionary<string, string>();

            foreach (var cat in raw.yml_catalog.shop.categories.category)
            {
                string catid = cat["@id"];
                string name = cat["#cdata-section"];
                string parentId = cat["@parentId"] != null ? (string)cat["@parentId"] : null;

                categoryMap[catid] = name;
                categoryList.Add(new CategoryInfo
                {
                    Id = catid,
                    Name = name,
                    ParentId = parentId
                });
            }

            CategoryTree ct = new CategoryTree();
           
            var categoryTree = ct.BuildCategoryTree(categoryList);
            ViewData["CategoryTree"] = categoryTree;
            ViewBag.CategoryName = categoryMap.ContainsKey(id.ToString()) ? categoryMap[id.ToString()] : "Усі товари";

            List<string> allowedCategoryIds = GetAllChildCategoryIds(categoryList, id.ToString());


            ViewBag.MetaTitle = $"{ViewBag.CategoryName} — Купити в Україні | Агротехніка Львів";
            ViewBag.MetaDescription = $"Великий вибір товарів у категорії «{ViewBag.CategoryName}». Купити {ViewBag.CategoryName.ToString().ToLower()} з доставкою по Україні від Агротехніка Львів.";


            // Товари
            var offers = raw.yml_catalog.shop.offers.offer;
            var products = new List<ProductModel>();

          
            foreach (var item in offers)
            {
                string prodCatId = item.categoryId;
                string priceStr = item.price?.ToString();
                decimal price = 0;
                Decimal.TryParse(priceStr, out price);

                bool isAvailable = item["@available"]?.ToString().ToLower() == "true";

                if (allowedCategoryIds.Contains(prodCatId) && price > 0 && isAvailable)
                {
                    products.Add(new ProductModel
                    {
                        Id = item["@id"],
                        Name = item.name["#cdata-section"]?.ToString(),
                        Price = item.price,
                        CategoryId = prodCatId,
                        CategoryName = categoryMap.ContainsKey(prodCatId) ? categoryMap[prodCatId] : "Невідома категорія",
                        Url = item.url,
                        Discount = item.discount,
                        Top = item.top,
                        New = item.@new,
                        Available = isAvailable,
                        Description = item.name["#cdata-section"]?.ToString()
                    });
                }
            }




            // Пагінація
            int totalItems = products.Count;
            var pagedProducts = products
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.Categories = categoryMap.OrderBy(x => x.Value).ToList();
            ViewBag.SelectedCategoryId = id;



            ViewData["LatestProducts"] = pagedProducts;
            
            

            return View();
        }

        public ActionResult Info(int id, int page = 1)
        {
            ViewBag.Display = 1;
            int pageSize = 16;

            string filePath = Server.MapPath("~/Data/products.json");
            string jsonContent = System.IO.File.ReadAllText(filePath);
            dynamic raw = JsonConvert.DeserializeObject(jsonContent);

            // Категорії
            var categoryList = new List<CategoryInfo>();
            var categoryMap = new Dictionary<string, string>();

            foreach (var cat in raw.yml_catalog.shop.categories.category)
            {
                string catid = cat["@id"];
                string name = cat["#cdata-section"];
                string parentId = cat["@parentId"] != null ? (string)cat["@parentId"] : null;

                categoryMap[catid] = name;
                categoryList.Add(new CategoryInfo
                {
                    Id = catid,
                    Name = name,
                    ParentId = parentId
                });
            }

            CategoryTree ct = new CategoryTree();

            var categoryTree = ct.BuildCategoryTree(categoryList);
            ViewData["CategoryTree"] = categoryTree;
            

            List<string> allowedCategoryIds = GetAllChildCategoryIds(categoryList, id.ToString());

            // Товари
            var offers = raw.yml_catalog.shop.offers.offer;
            var products = new List<ProductModel>();

            switch (id)
            {
                case 1:

                    ViewBag.CategoryName = "Акційні товари";

                    foreach (var item in offers)
                    {
                        if (item.discount > 0)
                        {
                            string catId = item.categoryId?.ToString();

                            products.Add(new ProductModel
                            {
                                Id = item["@id"],
                                Name = item.name["#cdata-section"],
                                Price = item.price,
                                CategoryId = catId,
                                CategoryName = categoryMap.ContainsKey(catId) ? categoryMap[catId] : "Невідома категорія",
                                Url = item.url,
                                Discount = item.discount,
                                Top = item.top,
                                New = item.@new,
                                Available = item["@available"]?.ToString().ToLower() == "true",
                                Description = item.description["#cdata-section"]
                            });

                        }
                    }

                    break;

                case 2:
                    ViewBag.CategoryName = "Хіти продажу";

                    foreach (var item in offers)
                    {
                        if (item.top == true)
                        {
                            string catId = item.categoryId?.ToString();

                            products.Add(new ProductModel
                            {
                                Id = item["@id"],
                                Name = item.name["#cdata-section"],
                                Price = item.price,
                                CategoryId = catId,
                                CategoryName = categoryMap.ContainsKey(catId) ? categoryMap[catId] : "Невідома категорія",
                                Url = item.url,
                                Discount = item.discount,
                                Top = item.top,
                                New = item.@new,
                                Available = item["@available"]?.ToString().ToLower() == "true",
                                Description = item.description["#cdata-section"]
                            });

                        }
                    }
                    break;

                case 3:
                    ViewBag.CategoryName = "Новинки";

                    foreach (var item in offers)
                    {
                        if (item.@new == true)
                        {
                            string catId = item.categoryId?.ToString();

                            products.Add(new ProductModel
                            {
                                Id = item["@id"],
                                Name = item.name["#cdata-section"],
                                Price = item.price,
                                CategoryId = catId,
                                CategoryName = categoryMap.ContainsKey(catId) ? categoryMap[catId] : "Невідома категорія",
                                Url = item.url,
                                Discount = item.discount,
                                Top = item.top,
                                New = item.@new,
                                Available = item["@available"]?.ToString().ToLower() == "true",
                                Description = item.description["#cdata-section"]
                            });

                        }
                    }
                    break;

                default:
                    foreach (var item in offers)
                    {
                        if (item.discount > 0)
                        {
                            string catId = item.categoryId?.ToString();
                            products.Add(new ProductModel
                            {
                                Id = item["@id"],
                                Name = item.name["#cdata-section"],
                                Price = item.price,
                                CategoryId = item.categoryId,
                                CategoryName = categoryMap.ContainsKey(item.categoryId) ? categoryMap[item.categoryId] : "Невідома категорія",
                                Url = item.url,
                                Discount = item.discount,
                                Top = item.top,
                                New = item.@new,
                                Available = item.aviable,
                                Description = item.description["#cdata-section"]
                            });
                        }
                    }
                    break;

            }

            




            


            




            // Пагінація
            int totalItems = products.Count;
            var pagedProducts = products
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.Categories = categoryMap.OrderBy(x => x.Value).ToList();
            ViewBag.SelectedCategoryId = id;



            ViewData["LatestProducts"] = pagedProducts;



            return View();
        }

        private List<string> GetAllChildCategoryIds(List<CategoryInfo> categories, string parentId)
        {
            var result = new List<string> { parentId };

            var children = categories.Where(c => c.ParentId == parentId).ToList();
            foreach (var child in children)
            {
                result.AddRange(GetAllChildCategoryIds(categories, child.Id));
            }

            return result;
        }

    }
}