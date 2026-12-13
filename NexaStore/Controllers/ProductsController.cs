using Microsoft.AspNetCore.Mvc;

namespace NexaStore.Controllers
{
    public class ProductsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}