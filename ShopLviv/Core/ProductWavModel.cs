using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ShopLviv.Core
{
    public class ProductDto
    {
        public string Guid { get; set; }
        public string Name { get; set; }
        public string CategoryId { get; set; }
        public int Price { get; set; }
        public WavModelParam Wav { get; set; }
    }

    public class WavModelParam
    {
        public string Param { get; set; }
        public string Height { get; set; }
        public string Size { get; set; }
    }
}