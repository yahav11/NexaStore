using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexaStore.Data;
using NexaStore.Services;
using System.Security.Claims;
using NexaStore.Models;
using Npgsql;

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(
    Guid checkoutId,
    string paymentOutcome)
        {
            string userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;

            if (checkoutId == Guid.Empty ||
                (paymentOutcome != "success" &&
                 paymentOutcome != "failure"))
            {
                return BadRequest();
            }

            // Check whether this checkout was already completed.
            var existingOrder = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.CheckoutId == checkoutId);

            if (existingOrder != null)
            {
                if (existingOrder.UserId != userId)
                {
                    return BadRequest();
                }

                TempData["CartMessage"] =
                    "This payment has already been completed.";

                return RedirectToAction("Index", "Cart");
            }

            // Simulate a failed payment without changing the database.
            if (paymentOutcome == "failure")
            {
                TempData["CartMessage"] =
                    "Payment failed. No order was created.";

                return RedirectToAction("Index");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var cart = await _context.Carts
                    .AsNoTracking()
                    .Include(c => c.CartItems)
                        .ThenInclude(ci => ci.Product)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null || !cart.CartItems.Any())
                {
                    await transaction.RollbackAsync();

                    TempData["CartMessage"] = "Your cart is empty.";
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
                foreach (var item in cart.CartItems.OrderBy(ci => ci.ProductId))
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

                    // Atomic stock update.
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

                            return RedirectToAction("Index", "Cart");
                        }

                        TempData["CartMessage"] =
                            "Insufficient stock. Please review your cart.";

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

                // Remove only the items belonging to this cart.
                int deletedItems = await _context.CartItems
                    .Where(ci => ci.CartId == cart.Id)
                    .ExecuteDeleteAsync();

                // Prevent two checkouts from purchasing the same cart.
                if (deletedItems != cart.CartItems.Count)
                {
                    await transaction.RollbackAsync();

                    TempData["CartMessage"] =
                        "Your cart has changed. Please try again.";

                    return RedirectToAction("Index", "Cart");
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
                      pgEx.SqlState == PostgresErrorCodes.UniqueViolation)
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