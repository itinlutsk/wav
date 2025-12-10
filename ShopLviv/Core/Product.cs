using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Xml.Linq;

namespace ShopLviv.Core
{
    public class ProductBm
    {
        public string Id { get; set; }                     // <Ид>
        public string Barcode { get; set; }                // <Штрихкод>
        public string Article { get; set; }                // <Артикул>
        public string Code { get; set; }                   // <Код>
        public string Name { get; set; }                   // <Наименование>
        public Unit BaseUnit { get; set; }                 // <БазоваяЕдиница>
        public string CategoryId { get; set; }             // <Категория>
        public string Country { get; set; }                // <Страна>
        public List<PropertyValue> PropertyValues { get; set; } = new List<PropertyValue>();
        public List<Requisite> Requisites { get; set; } = new List<Requisite>();
        public List<string> PropertyIds { get; set; } = new List<string>();

    }

    public class CategoryBm
    {
        public string Id { get; set; }
        public string Name { get; set; }

    }

    public class CategoryStats
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int ProductCount { get; set; }

        // Список ID властивостей, які відносяться до цієї категорії
        public List<string> PropertyIds { get; set; } = new List<string>();

        public List<string> PropertyNames { get; set; } = new List<string>();
    }

    public class PropertyDict
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }



    public class Unit
    {
        public string Code { get; set; }                   // <БазоваяЕдиница Код="...">
        public string FullName { get; set; }               // <БазоваяЕдиница НаименованиеПолное="...">
        public string IntlCode { get; set; }               // <БазоваяЕдиница МеждународноеСокращение="...">
    }

    public class PropertyValue
    {
        public string Id { get; set; }                     // <ЗначенияСвойства><Ид>
        public string Value { get; set; }                  // <ЗначенияСвойства><Значение>
    }

    public class Requisite
    {
        public string Name { get; set; }                   // <ЗначениеРеквизита><Наименование>
        public string Value { get; set; }                  // <ЗначениеРеквизита><Значение>
    }
}