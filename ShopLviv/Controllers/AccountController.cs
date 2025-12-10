using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin.Security;
using Newtonsoft.Json;
using ShopLviv.Core;
using ShopLviv.Models;

namespace ShopLviv.Controllers
{

    public class AccountController : Controller
    {


        public AccountController()
        {
        }
        [HttpGet]
        public ActionResult Login()
        { 
           return View();
        }

        [HttpPost]
        public ActionResult Login(string email_username, string password)
        {
            string filePath = Server.MapPath("~/Data/users.json");
            var json = System.IO.File.ReadAllText(filePath);
            var users = JsonConvert.DeserializeObject<List<SimpleUser>>(json);

            var user = users.FirstOrDefault(u => u.Username == email_username && u.Password == password);

            if (user != null)
            {
                Session["User"] = user.Username;
                return RedirectToAction("Index", "Cms");
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }

           
        }

        public ActionResult Logout()
        {
            Session.Clear(); // або Session.Abandon()
            return RedirectToAction("Login", "Account");
        }



    }
}