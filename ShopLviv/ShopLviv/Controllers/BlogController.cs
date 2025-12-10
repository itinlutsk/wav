using Newtonsoft.Json;
using ShopLviv.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;

namespace ShopLviv.Controllers
{
    public class BlogController : Controller
    {
        // GET: Blog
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


          




            string blogJsonPath = Server.MapPath("~/Data/blog.json");
            List<BlogModel> blogs = new List<BlogModel>();



            if (System.IO.File.Exists(blogJsonPath))
            {
                var jsonData = System.IO.File.ReadAllText(blogJsonPath);
                blogs = JsonConvert.DeserializeObject<List<BlogModel>>(jsonData) ?? new List<BlogModel>();
            }

            return View(blogs);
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

        public ActionResult Details(int id)
        {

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


            string blogJsonPath = Server.MapPath("~/Data/blog.json");
            List<BlogModel> blogs = new List<BlogModel>();

            // Завантаження блогу
            if (System.IO.File.Exists(blogJsonPath))
            {
                var jsonData = System.IO.File.ReadAllText(blogJsonPath);
                blogs = JsonConvert.DeserializeObject<List<BlogModel>>(jsonData) ?? new List<BlogModel>();
            }

            // Пошук потрібного запису
            var blog = blogs.FirstOrDefault(b => b.id == id);
            if (blog != null)
            {
                ViewBag.Title = blog.Title;
                ViewBag.Description = Regex.Replace(blog.Text ?? "", "<.*?>", string.Empty)
                                            .Trim()
                                            .Take(160) // перші 160 символів
                                            .Aggregate("", (s, c) => s + c);
            }


            ViewData["Blog"] = blogs.Take(3);
            if (blog == null)
            {
                return HttpNotFound("Блог не знайдено.");
            }

            return View(blog);
        }

    }
}