using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaStore.Data;
using NexaStore.Models;
using System.Security.Claims;

namespace NexaStore.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var cart = await _context.Carts
                .AsNoTracking()
                .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
            {
                cart = new Cart();
            }

            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p =>
                    p.Id == productId &&
                    !p.IsHidden &&
                    !p.IsDeleted);

            if (product == null)
            {
                return NotFound("This product is not available.");
            }

            if (product.StockQuantity < 1)
            {
                TempData["CartMessage"] = "This product is out of stock.";
                return RedirectToAction("Details", "Products",
                    new { id = productId });
            }

            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _context.Carts.Add(cart);
            }

            var existingItem = cart.CartItems
                .FirstOrDefault(ci => ci.ProductId == productId);

            if (existingItem == null)
            {
                cart.CartItems.Add(new CartItem
                {
                    ProductId = productId,
                    Quantity = 1
                });
            }
            else
            {
                if (existingItem.Quantity >= product.StockQuantity)
                {
                    TempData["CartMessage"] = "Not enough stock available.";
                    return RedirectToAction("Index");
                }

                existingItem.Quantity++;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var item = await _context.CartItems
                .Include(ci => ci.Cart)
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci =>
                    ci.Id == cartItemId &&
                    ci.Cart.UserId == userId);

            if (item == null)
            {
                return NotFound("The cart item was not found.");
            }

            if (item.Product.IsHidden || item.Product.IsDeleted ||
                item.Product.StockQuantity < 1)
            {
                TempData["CartMessage"] =
                    "This product is no longer available. Please remove it from your cart.";
                return RedirectToAction("Index");
            }

            if (quantity < 1 || quantity > item.Product.StockQuantity)
            {
                TempData["CartMessage"] = "Invalid quantity or insufficient stock.";
                return RedirectToAction("Index");
            }

            item.Quantity = quantity;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var item = await _context.CartItems
                .FirstOrDefaultAsync(ci =>
                    ci.Id == cartItemId &&
                    ci.Cart.UserId == userId);

            if (item == null)
            {
                return NotFound("The cart item was not found.");
            }

            _context.CartItems.Remove(item);

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
    }
}
