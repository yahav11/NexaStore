using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NexaStore.Data;
using NexaStore.Models;
using NexaStore.ViewModels;

namespace NexaStore.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class AdminOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Customer Management

        [HttpGet]
        public async Task<IActionResult> Customers()
        {
            var customers = await (
                from user in _context.Users
                join userRole in _context.UserRoles
                    on user.Id equals userRole.UserId
                join role in _context.Roles
                    on userRole.RoleId equals role.Id
                where role.Name == "Customer"
                orderby user.Email
                select new AdminCustomerViewModel
                {
                    Id = user.Id,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    OrderCount = _context.Orders
                        .Count(o => o.UserId == user.Id)
                })
                .ToListAsync();

            return View(customers);
        }

        [HttpGet]
        public async Task<IActionResult> CustomerOrders(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var customer = await (
                from user in _context.Users
                join userRole in _context.UserRoles
                    on user.Id equals userRole.UserId
                join role in _context.Roles
                    on userRole.RoleId equals role.Id
                where user.Id == id && role.Name == "Customer"
                select user)
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (customer == null)
            {
                return NotFound();
            }

            var orders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.UserId == id)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var model = new AdminCustomerOrdersViewModel
            {
                CustomerId = customer.Id,
                CustomerName = customer.UserName ?? string.Empty,
                CustomerEmail = customer.Email ?? string.Empty,
                Orders = orders
            };

            return View(model);
        }

        // Order Management

        [HttpGet]
        public async Task<IActionResult> Orders()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // Order Status Management

        [HttpGet]
        public async Task<IActionResult> UpdateStatus(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (GetNextStatus(order.Status) == null)
            {
                return RedirectToAction(
                    nameof(OrderDetails), new { id });
            }

            LoadAllowedStatuses(order.Status);

            var model = new AdminOrderStatusViewModel
            {
                Id = order.Id
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id, AdminOrderStatusViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            var nextStatus = GetNextStatus(order.Status);

            if (nextStatus == null)
            {
                TempData["ErrorMessage"] =
                    "This order cannot be advanced further.";

                return RedirectToAction(
                    nameof(OrderDetails), new { id });
            }

            if (model.NewStatus != nextStatus)
            {
                ModelState.AddModelError(
                    nameof(model.NewStatus),
                    "Invalid order status transition.");
            }

            if (!ModelState.IsValid)
            {
                LoadAllowedStatuses(order.Status);

                return View(model);
            }

            OrderStatus currentStatus = order.Status;
            OrderStatus newStatus = nextStatus.Value;

            int updatedRows = await _context.Orders
                .Where(o => o.Id == id &&
                    o.Status == currentStatus)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(o => o.Status, newStatus));

            if (updatedRows == 0)
            {
                TempData["ErrorMessage"] =
                    "The order status has changed. Please try again.";

                return RedirectToAction(
                    nameof(OrderDetails), new { id });
            }

            TempData["SuccessMessage"] =
                "Order status updated successfully.";

            return RedirectToAction(
                nameof(OrderDetails), new { id });
        }

        private OrderStatus? GetNextStatus(
            OrderStatus currentStatus)
        {
            return currentStatus switch
            {
                OrderStatus.Pending =>
                    OrderStatus.Processing,

                OrderStatus.Processing =>
                    OrderStatus.Shipped,

                OrderStatus.Shipped =>
                    OrderStatus.Delivered,

                _ => null
            };
        }

        private void LoadAllowedStatuses(
            OrderStatus currentStatus)
        {
            ViewBag.CurrentStatus = currentStatus;

            var allowedStatuses = new List<SelectListItem>();

            var nextStatus = GetNextStatus(currentStatus);

            if (nextStatus.HasValue)
            {
                allowedStatuses.Add(new SelectListItem
                {
                    Value = nextStatus.Value.ToString(),
                    Text = nextStatus.Value.ToString()
                });
            }

            ViewBag.AllowedStatuses = allowedStatuses;
        }
    }
}