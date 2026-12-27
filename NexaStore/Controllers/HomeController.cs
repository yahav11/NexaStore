using Microsoft.AspNetCore.Mvc;
using NexaStore.Models;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using NexaStore.Data;

namespace NexaStore.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
            ViewBag.ProductCount = await _context.Products
                .CountAsync(p => !p.IsDeleted && !p.IsHidden);

            return View();
        }
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
