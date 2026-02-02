using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopLviv.Core
{

    public class ParamModel
    {
        public string Value { get; set; }
    }

    
    public class BlogModel
    {
        public int id { get; set; }
        public string Title { get; set; }
        public string Text { get; set; }
    }

    public class ProductModel
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Vendor { get; set; }
        public string CategoryId { get; set; }
        public string CategoryName { get; set; } 
        public string Price { get; set; }
        public string Image { get; set; }
        public string Url { get; set; }
        public bool Available { get; set; }
      
        public string Article { get; set; }

        public bool Top { get; set; }
        public int Discount { get; set; }

        public string Description { get; set; }

        public bool New { get; set; }

        public List<string> Images { get; set; } = new List<string>();
        public List<ParamModel> Params { get; set; } = new List<ParamModel>();
    }

    public class OrderInfo
    {
        public int OrderId { get; set; }
        public string FullName { get; set; }
        public string PaymentType { get; set; }
        public string Phone { get; set; }
        public string CitySearch { get; set; }
        public string Warehouse { get; set; }
        public int TotalSum { get; set; }
    }



}