
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaStore.Data;
using NexaStore.Models;
using NexaStore.Services;
using Npgsql;
using System.Security.Claims;

namespace NexaStore.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CheckoutController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? buyNowProductId)
        {
            string userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;

            Cart? cart;

            if (buyNowProductId.HasValue)
            {
                var product = await _context.Products
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p =>
                        p.Id == buyNowProductId.Value &&
                        !p.IsHidden &&
                        !p.IsDeleted);

                if (product == null)
                {
                    return NotFound("This product is not available.");
                }

                if (product.StockQuantity < 1)
                {
                    TempData["CartMessage"] =
                        "This product is out of stock.";

                    return RedirectToAction(
                        "Details", "Products",
                        new { id = product.Id });
                }

                // Temporary cart for Buy Now.
                // The customer's real cart is not modified.
                cart = new Cart
                {
                    UserId = userId,
                    CartItems = new List<CartItem>
                    {
                        new CartItem
                        {
                            ProductId = product.Id,
                            Product = product,
                            Quantity = 1
                        }
                    }
                };

                ViewBag.BuyNowProductId = product.Id;
            }
            else
            {
                // Regular checkout uses the customer's cart.
                cart = await _context.Carts
                    .AsNoTracking()
                    .Include(c => c.CartItems)
                        .ThenInclude(ci => ci.Product)
                    .FirstOrDefaultAsync(c => c.UserId == userId);
            }

            if (cart == null || !cart.CartItems.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            DateTime utcNow = DateTime.UtcNow;

            ViewBag.Total = cart.CartItems.Sum(item =>
                ProductPriceService.GetCurrentPrice(
                    item.Product, utcNow) * item.Quantity);

            ViewBag.CheckoutId = Guid.NewGuid();

            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(
            Guid checkoutId,
            string paymentOutcome,
            int? buyNowProductId)
        {
            string userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;

            if (!ModelState.IsValid || checkoutId == Guid.Empty ||
                (paymentOutcome != "success" &&
                 paymentOutcome != "failure") ||
                (buyNowProductId.HasValue &&
                 buyNowProductId.Value < 1))
            {
                return BadRequest("Invalid checkout request. Please return to your cart and try again.");
            }

            // Prevent completing the same checkout twice.
            var existingOrder = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.CheckoutId == checkoutId);

            if (existingOrder != null)
            {
                if (existingOrder.UserId != userId)
                {
                    return BadRequest("Invalid checkout request. Please return to your cart and try again.");
                }

                TempData["CartMessage"] =
                    "This payment has already been completed.";

                return RedirectToAction("Index", "Cart");
            }

            // Simulated failed payment.
            if (paymentOutcome == "failure")
            {
                TempData["CartMessage"] =
                    "Payment failed. No order was created.";

                return RedirectToAction(
                    "Index",
                    new { buyNowProductId });
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                Cart? cart;

                if (buyNowProductId.HasValue)
                {
                    // Buy Now: load only the selected product.
                    var product = await _context.Products
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p =>
                            p.Id == buyNowProductId.Value &&
                            !p.IsHidden &&
                            !p.IsDeleted);

                    if (product == null)
                    {
                        await transaction.RollbackAsync();
                        return NotFound("This product is not available.");
                    }

                    cart = new Cart
                    {
                        UserId = userId,
                        CartItems = new List<CartItem>
                        {
                            new CartItem
                            {
                                ProductId = product.Id,
                                Product = product,
                                Quantity = 1
                            }
                        }
                    };
                }
                else
                {
                    // Regular checkout: load the real cart.
                    cart = await _context.Carts
                        .AsNoTracking()
                        .Include(c => c.CartItems)
                            .ThenInclude(ci => ci.Product)
                        .FirstOrDefaultAsync(c =>
                            c.UserId == userId);
                }

                if (cart == null || !cart.CartItems.Any())
                {
                    await transaction.RollbackAsync();

                    TempData["CartMessage"] =
                        "Your cart is empty.";

                    return RedirectToAction("Index", "Cart");
                }

                DateTime utcNow = DateTime.UtcNow;

                var order = new Order
                {
                    UserId = userId,
                    CheckoutId = checkoutId,
                    OrderDate = utcNow,
                    Status = OrderStatus.Pending
                };

                decimal totalPrice = 0;

                // Process products in a consistent order.
                foreach (var item in cart.CartItems
                    .OrderBy(ci => ci.ProductId))
                {
                    var product = item.Product;

                    if (item.Quantity < 1 ||
                        product.IsHidden ||
                        product.IsDeleted)
                    {
                        await transaction.RollbackAsync();

                        TempData["CartMessage"] =
                            "One of the products is no longer available.";

                        return RedirectToAction("Index", "Cart");
                    }

                    decimal currentPrice =
                        ProductPriceService.GetCurrentPrice(
                            product, utcNow);

                    // Atomic stock update prevents negative stock.
                    int updatedRows = await _context.Products
                        .Where(p =>
                            p.Id == product.Id &&
                            !p.IsHidden &&
                            !p.IsDeleted &&
                            p.StockQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(
                                p => p.StockQuantity,
                                p => p.StockQuantity - item.Quantity));

                    if (updatedRows != 1)
                    {
                        await transaction.RollbackAsync();

                        var completedOrder = await _context.Orders
                            .AsNoTracking()
                            .FirstOrDefaultAsync(o =>
                                o.CheckoutId == checkoutId &&
                                o.UserId == userId);

                        if (completedOrder != null)
                        {
                            TempData["CartMessage"] =
                                "This payment has already been completed.";
                        }
                        else
                        {
                            TempData["CartMessage"] =
                                "Insufficient stock. Please review your cart.";
                        }

                        return RedirectToAction("Index", "Cart");
                    }

                    order.OrderItems.Add(new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price,
                        DiscountPrice = currentPrice < product.Price
                            ? currentPrice
                            : null
                    });

                    totalPrice += currentPrice * item.Quantity;
                }

                order.TotalPrice = totalPrice;

                // Only regular checkout clears the real cart.
                if (!buyNowProductId.HasValue)
                {
                    int deletedItems = await _context.CartItems
                        .Where(ci => ci.CartId == cart.Id)
                        .ExecuteDeleteAsync();

                    if (deletedItems != cart.CartItems.Count)
                    {
                        await transaction.RollbackAsync();

                        TempData["CartMessage"] =
                            "Your cart has changed. Please try again.";

                        return RedirectToAction("Index", "Cart");
                    }
                }

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["CartMessage"] =
                    $"Payment successful! Order #{order.Id} was created.";

                return RedirectToAction("Index", "Cart");
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pgEx &&
                      pgEx.SqlState ==
                          PostgresErrorCodes.UniqueViolation)
            {
                await transaction.RollbackAsync();

                var completedOrder = await _context.Orders
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o =>
                        o.CheckoutId == checkoutId &&
                        o.UserId == userId);

                TempData["CartMessage"] = completedOrder != null
                    ? "This payment has already been completed."
                    : "The order could not be completed. Please try again.";

                return RedirectToAction("Index", "Cart");
            }
        }
    }
}
