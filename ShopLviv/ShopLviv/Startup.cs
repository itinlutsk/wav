using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(ShopLviv.Startup))]
namespace ShopLviv
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
