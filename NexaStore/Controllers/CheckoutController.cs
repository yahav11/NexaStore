using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaStore.Data;
using NexaStore.Services;
using System.Security.Claims;

namespace NexaStore.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CheckoutController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            string userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;

            var cart = await _context.Carts
                .AsNoTracking()
                .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            var utcNow = DateTime.UtcNow;

            ViewBag.Total = cart.CartItems.Sum(item =>
                ProductPriceService.GetCurrentPrice(
                    item.Product, utcNow) * item.Quantity);

            ViewBag.CheckoutId = Guid.NewGuid();

            return View(cart);
        }
    }
}