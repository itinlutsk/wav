using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web;

namespace ShopLviv.Core
{

    public static class AppConfig
    {
        public static readonly string TelegramBotToken = "8585061696:AAEZTtBenXJ-rw3ymHXRneJhJ5SYFLSB9bc";
        public static readonly string TelegramChatId = "-4996028802";

        public static readonly string MonoApiToken = "uMWrqQENuAWiE_125KJuz32JEeNVI8CB3dt1vau9jl8s";
        public static string MonoPublicKeyBase64; // кеш для перевірки підпису

    }
   
    public class SimpleUser
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
    public static class GeoHelper
    {
        public static string GetLocationByIP(string ip)
        {
            if (string.IsNullOrEmpty(ip) ||
                ip == "127.0.0.1" ||
                ip == "::1" ||
                ip.StartsWith("192.") ||
                ip.StartsWith("10.") ||
                ip.StartsWith("172."))
            {
                return "\n📍 Локація: Локальний доступ (не визначається)";
            }

            try
            {
                using (var client = new WebClient())
                {
                    string json = client.DownloadString($"https://ipinfo.io/{ip}/json");
                    dynamic locationData = JsonConvert.DeserializeObject(json);

                    string city = locationData.city ?? "";
                    string region = locationData.region ?? "";
                    string country = locationData.country ?? "";

                    string[] parts = new[] { city, region, country }
                        .Where(p => !string.IsNullOrWhiteSpace(p))
                        .ToArray();

                    if (parts.Length == 0)
                        return "\n📍 Локація: не вдалося визначити";

                    return $"\n📍 Локація (за IP): {string.Join(", ", parts)}";
                }
            }
            catch
            {
                return "\n📍 Локація: недоступна";
            }
        }

    }

    public class Core
    {
    }
    public class Product
    {
        public string product_code { get; set; }
        public string product_name { get; set; }
        public decimal price { get; set; }
        public string unit { get; set; }
        public string keywords { get; set; }
        public string description { get; set; }
        public string image_url { get; set; }
        public string availability { get; set; }
        public string category { get; set; }
        public string title { get; set; }
        public string description_meta { get; set; }
        public string product_url { get; set; }
    }

    public static class StringExtensions
    {
        public static string Truncate(this string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "...";
        }
    }
}