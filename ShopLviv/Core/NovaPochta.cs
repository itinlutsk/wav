
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace ShopLviv.Core
{
    public class NovaPoshtaService
    {
        private readonly string _apiKey;
        private readonly string _url = "https://api.novaposhta.ua/v2.0/json/";

        public NovaPoshtaService(string apiKey)
        {
            _apiKey = apiKey;
        }

        private async Task<JObject> PostAsync(object request)
        {
            string json = JsonConvert.SerializeObject(request);

            using (var client = new HttpClient())
            {
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(_url, content);
                response.EnsureSuccessStatusCode();
                string result = await response.Content.ReadAsStringAsync();
                return JObject.Parse(result);
            }
        }

        // Отримати міста
        public async Task<List<CityDto>> GetCitiesAsync(string search)
        {
            var request = new
            {
                apiKey = _apiKey,
                modelName = "Address",
                calledMethod = "getCities",
                methodProperties = new
                {
                    FindByString = search
                }
            };

            var result = await PostAsync(request);
            var cities = new List<CityDto>();

            foreach (var c in result["data"])
            {
                cities.Add(new CityDto
                {
                    Ref = c["Ref"].ToString(),
                    Name = c["Description"].ToString()
                });
            }

            return cities;
        }

        // Отримати відділення по місту
        public async Task<List<WarehouseDto>> GetWarehousesAsync(string cityRef)
        {
            var request = new
            {
                apiKey = _apiKey,
                modelName = "Address",
                calledMethod = "getWarehouses",
                methodProperties = new
                {
                    CityRef = cityRef
                }
            };

            var result = await PostAsync(request);
            var warehouses = new List<WarehouseDto>();

            foreach (var w in result["data"])
            {
                warehouses.Add(new WarehouseDto
                {
                    Ref = w["Ref"].ToString(),
                    Name = w["Description"].ToString()
                });
            }

            return warehouses;
        }

        public class CityDto
        {
            public string Ref { get; set; }
            public string Name { get; set; }
        }

        public class WarehouseDto
        {
            public string Ref { get; set; }
            public string Name { get; set; }
        }
    }

}