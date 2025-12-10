using Grpc.Core;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopLviv.Core
{
    public class CategoryInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ParentId { get; set; }
        public string FullName { get; set; }

        public static IEnumerable<CategoryInfo> LoadCategory()
        {
            string filePath = System.Web.Hosting.HostingEnvironment.MapPath("~/Data/products.json");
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

            return sortedCategories;
        }
    }

    public class CategoryTree
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ParentId { get; set; }
        public List<CategoryTree> Children { get; set; } = new List<CategoryTree>();

        public CategoryTree()
        { 
        
        }

        public List<CategoryTree> BuildCategoryTree(List<CategoryInfo> categories)
        {
            var lookup = categories.ToDictionary(c => c.Id);
            var tree = new List<CategoryTree>();
            var map = new Dictionary<string, CategoryTree>();

            foreach (var cat in categories)
            {
                var node = new CategoryTree
                {
                    Id = cat.Id,
                    Name = cat.Name,
                    ParentId = cat.ParentId
                };
                map[cat.Id] = node;
            }

            foreach (var cat in map.Values)
            {
                if (!string.IsNullOrEmpty(cat.ParentId) && map.ContainsKey(cat.ParentId))
                {
                    map[cat.ParentId].Children.Add(cat);
                }
                else
                {
                    tree.Add(cat); // верхній рівень
                }
            }

            return tree;
        }
    }

}