using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ShopLviv.Core;
using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;



namespace ShopLviv.Controllers
{
    public class ProductController : BaseController
    {

        private readonly NovaPoshtaService _npService = new NovaPoshtaService("75584b06d658b370093167b9bed142a0");

        public ProductController()
        {
            ViewBag.Categories = CategoryInfo.LoadCategory();
        }

        [HttpPost]
        public ActionResult CreateOrder(string fullName, string paymentType, string phone, string citySearch, string warehouse, int totalSum)
        {
            OrderInfo order = new OrderInfo
            {
                OrderId = new Random().Next(100000, 999999),
                FullName = fullName,
                PaymentType = paymentType,
                Phone = phone,
                CitySearch = citySearch,
                Warehouse = warehouse,
                TotalSum = totalSum
            };

            if (order.PaymentType == "1") // Оплата при отриманні
            {
                order.PaymentType = "Оплата при отриманні";
                SendToTelegram(order);
                ClearBasket();
                return Redirect("~/Success.html");
            }
            else if (order.PaymentType == "2") // Онлайн оплата (Mono)
            {
                Session["PendingOrder"] = order;
                string redirectUrl = CreateMonoInvoice(order);

                if (string.IsNullOrWhiteSpace(redirectUrl))
                {
                    TempData["PaymentError"] = "Система оплати тимчасово перевантажена. Спробуйте пізніше.";
                    return Redirect("~/404.html"); // дружнє повідомлення
                }

                return Redirect(redirectUrl);
            }


            return Content("Невідомий тип оплати");
        }

        private List<BasketItem> GetBasketItems()
        {
            var cookieValue = Request.Cookies?["basket"]?.Value;

            if (string.IsNullOrEmpty(cookieValue))
                return new List<BasketItem>();

            try
            {
                var json = Uri.UnescapeDataString(cookieValue);
                return JsonConvert.DeserializeObject<List<BasketItem>>(json)
                       ?? new List<BasketItem>();
            }
            catch
            {
                return new List<BasketItem>();
            }
        }

        private string CreateMonoInvoice(OrderInfo order)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-Token", AppConfig.MonoApiToken);

                var body = new
                {
                    amount = (int)order.TotalSum * 100,
                    ccy = 980,
                    merchantPaymInfo = new
                    {
                        reference = $"order_{order.OrderId}",
                        destination = "Оплата замовлення " + order.OrderId,
                        comment = order.FullName
                    },
                    redirectUrl = "https://wav.com.ua/Success.html",
                    webHookUrl = "https://wav.com.ua/api/mono/webhook"
                };

                var json = JsonConvert.SerializeObject(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = client.PostAsync(
                    "https://api.monobank.ua/api/merchant/invoice/create",
                    content
                ).Result;

                var responseText = response.Content.ReadAsStringAsync().Result;

                var logPath = System.Web.Hosting.HostingEnvironment.MapPath("~/App_Data/MonoResponse.txt");

                if (!string.IsNullOrEmpty(logPath))
                {
                    System.IO.File.AppendAllText(logPath, responseText + Environment.NewLine);
                }

                dynamic result = JsonConvert.DeserializeObject(responseText);

                // Перевірка на помилку або null
                if (!response.IsSuccessStatusCode || result.invoiceUrl == null)
                {
                    // Повертаємо null, контролер обробить редірект
                    return null;
                }

                return result.invoiceUrl;
            }
        }




        //private string CreateMonoInvoice(OrderInfo order)
        //{
        //    var client = new HttpClient();
        //    client.DefaultRequestHeaders.Add("X-Token", AppConfig.MonoApiToken);


        //    var body = new
        //    {
        //        amount = order.TotalSum * 100, // копійки
        //        ccy = 980,


        //        merchantPaymInfo = new
        //        {
        //            reference = $"order_{order.OrderId}",
        //            destination = "Оплата замовлення " + order.OrderId,
        //            comment = order.FullName
        //        },
        //        redirectUrl = "https://wav.com.ua/Success.html",
        //        webHookUrl = "https://wav.com.ua/api/mono/webhook"
        //    };

        //    var json = JsonConvert.SerializeObject(body);
        //    var content = new StringContent(json, Encoding.UTF8, "application/json");

        //    var response = client.PostAsync("https://api.monobank.ua/api/merchant/invoice/create", content).Result;
        //    dynamic result = JsonConvert.DeserializeObject(response.Content.ReadAsStringAsync().Result);

        //    return result.invoiceUrl;
        //}


        [HttpPost]
        [Route("api/mono/webhook")]
        public ActionResult MonoWebhook()
        {
            string body = new StreamReader(Request.InputStream).ReadToEnd();
            string xSign = Request.Headers["X-Sign"];

            // Отримуємо/кешуємо публічний ключ
            if (string.IsNullOrEmpty(AppConfig.MonoPublicKeyBase64))
                AppConfig.MonoPublicKeyBase64 = GetMonoPublicKey();

            // Перевірка підпису
            if (!VerifySignatureBouncy(body, xSign, AppConfig.MonoPublicKeyBase64))
                return new HttpStatusCodeResult(401, "Invalid signature");

            dynamic data = JsonConvert.DeserializeObject(body);

            if (data.status == "success")
            {
                var order = (OrderInfo)Session["PendingOrder"];
                order.PaymentType = "Онлайн оплата (Mono)";

                SendToTelegram(order);
                ClearBasket();
            }

            return new HttpStatusCodeResult(200);
        }


        private string GetMonoPublicKey()
        {
        var client = new HttpClient();
        client.DefaultRequestHeaders.Add("X-Token", AppConfig.MonoApiToken);

        // Відправляємо GET запит
        var response = client.GetAsync("https://api.monobank.ua/api/merchant/pubkey").Result;
        response.EnsureSuccessStatusCode();

        var content = response.Content.ReadAsStringAsync().Result;

        // Відповідь: {"pubKey":"BASE64_KEY_HERE"}
        var json = JObject.Parse(content);
        return json["pubKey"].ToString();
    }

       
        private bool VerifySignatureBouncy(string body, string xSignBase64, string pubKeyBase64)
    {
        byte[] signature = Convert.FromBase64String(xSignBase64);
        byte[] bodyBytes = Encoding.UTF8.GetBytes(body);
        byte[] pubKeyBytes = Convert.FromBase64String(pubKeyBase64);

        // Парсимо публічний ключ
        var keyParam = (ECPublicKeyParameters)PublicKeyFactory.CreateKey(pubKeyBytes);

        var signer = SignerUtilities.GetSigner("SHA256withECDSA");
        signer.Init(false, keyParam);
        signer.BlockUpdate(bodyBytes, 0, bodyBytes.Length);

        return signer.VerifySignature(signature);
    }


        private void SendToTelegram(OrderInfo order)
        {
            var items = GetBasketItems();

            var sb = new StringBuilder();
            DateTime now = DateTime.Now;

            sb.AppendLine("🛒 Замовлення №" + order.OrderId );
            sb.AppendLine();

            sb.AppendLine($"📅 Дата: {now}");
            sb.AppendLine($"👤 Імʼя: {order.FullName}");
            sb.AppendLine($"📞 Телефон: {order.Phone}");
            sb.AppendLine($"🏙 Місто: {order.CitySearch}");
            sb.AppendLine($"📦 Відділення: {order.Warehouse}");
            sb.AppendLine($"💳 Тип оплати: {order.PaymentType}");
            sb.AppendLine();

            sb.AppendLine("📋 *Товари:*");

            int calculatedTotal = 0;

            foreach (var item in items)
            {
                int itemSum = item.Price * item.Count;
                calculatedTotal += itemSum;

                sb.AppendLine(
                    $"• {item.Name} ({item.Size}) × {item.Count} = {itemSum} грн"
                );
            }

            sb.AppendLine();
            sb.AppendLine($"💰 *Разом:* {order.TotalSum} грн");

            string message = sb.ToString();

            string url =
                $"https://api.telegram.org/bot{AppConfig.TelegramBotToken}/sendMessage" +
                $"?chat_id={AppConfig.TelegramChatId}" +
                $"&text={Uri.EscapeDataString(message)}" +
                $"&parse_mode=Markdown";

            var client = new HttpClient();
            client.GetAsync(url).Wait();
        }


        private void ClearBasket()
    {
        if (Request.Cookies["basket"] != null)
        {
            var cookie = new HttpCookie("basket") { Expires = DateTime.Now.AddDays(-1) };
            Response.Cookies.Add(cookie);
        }
    }





    public async Task<ActionResult> Cities(string term)
        {
            var cities = await _npService.GetCitiesAsync(term);
            return Json(cities, JsonRequestBehavior.AllowGet);
        }

        public async Task<ActionResult> Warehouses(string cityRef)
        {
            var warehouses = await _npService.GetWarehousesAsync(cityRef);
            return Json(warehouses, JsonRequestBehavior.AllowGet);
        }


        public ActionResult Details(string id)
        {


            ViewBag.RandomProducts = ProductDto.RandomItems();
            // Заповнюємо кошик у ViewBag
            SetBasketToViewBag();

            var product = ProductDto.GetByGuid(id);

            if (product == null)
                return Content("Product NOT FOUND: " + id);

            string folder = Server.MapPath($"~/Images/Products/{id}/");

            //var photos = Directory.Exists(folder)
            //    ? Directory.GetFiles(folder)
            //              .Select(Path.GetFileName)
            //              .Where(f => f.EndsWith(".png"))
            //              .ToList()
            //    : new List<string>();

            //ViewBag.Photos = photos;

            

            var photos = Directory.Exists(folder)
                ? Directory.GetFiles(folder)
                    .Select(Path.GetFileName)
                    .Where(f => f.EndsWith(".png"))
                    .ToList()
                : new List<string>();

            ViewBag.Photos = photos;
            ViewBag.PhotoPath = "/Images/Products/" + id + "/";


            return View(product);
        }

       


        // GET: Basket/Remove/{id}
        public ActionResult Remove(string id)
        {
            if (string.IsNullOrEmpty(id))
                return Redirect(Request.UrlReferrer?.ToString() ?? "/"); // якщо немає реферера — на головну

            // Читаємо cookie
            var basketCookie = Request.Cookies?["basket"]?.Value;

            List<BasketItem> basketItems;
            if (string.IsNullOrEmpty(basketCookie))
            {
                basketItems = new List<BasketItem>();
            }
            else
            {
                try
                {
                    var json = Uri.UnescapeDataString(basketCookie);
                    basketItems = JsonConvert.DeserializeObject<List<BasketItem>>(json);
                }
                catch
                {
                    basketItems = new List<BasketItem>();
                }
            }

            // Видаляємо позицію за Id
            basketItems.RemoveAll(x => x.Id.ToString() == id);

            // Оновлюємо cookie
            var newCookie = JsonConvert.SerializeObject(basketItems);
            Response.Cookies.Add(new HttpCookie("basket", newCookie)
            {
                Path = "/",
                Expires = DateTime.Now.AddDays(30)
            });

            return Redirect(Request.UrlReferrer?.ToString() ?? "/"); // якщо немає реферера — на головну
        }


      
        }


    }




