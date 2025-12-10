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