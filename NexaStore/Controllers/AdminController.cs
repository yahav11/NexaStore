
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
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        // Product Management

        [HttpGet]
        public async Task<IActionResult> Products()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategories();

            return View(new AdminProductCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            AdminProductCreateViewModel model)
        {
            bool categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == model.CategoryId);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "Please select a valid category.");
            }

            if (decimal.Round(model.Price, 2) != model.Price)
            {
                ModelState.AddModelError(
                    nameof(model.Price), "Price must have at most two decimal places.");
            }

            if (!ModelState.IsValid)
            {
                await LoadCategories(model.CategoryId);
                return View(model);
            }

            var product = new Product
            {
                Name = model.Name,
                Description = model.Description,
                ImageUrl = model.ImageUrl,
                Price = model.Price,
                StockQuantity = model.StockQuantity,
                Specifications = model.Specifications ?? string.Empty,
                CategoryId = model.CategoryId,
                IsHidden = false,
                IsDeleted = false
            };

            _context.Products.Add(product);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Products));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            var model = new AdminProductEditViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                ImageUrl = product.ImageUrl,
                Specifications = product.Specifications,
                CategoryId = product.CategoryId
            };

            await LoadCategories(model.CategoryId);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, AdminProductEditViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            bool categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == model.CategoryId);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "Please select a valid category.");
            }

            if (!ModelState.IsValid)
            {
                await LoadCategories(model.CategoryId);
                return View(model);
            }

            product.Name = model.Name;
            product.Description = model.Description;
            product.ImageUrl = model.ImageUrl;
            product.Specifications =
                model.Specifications ?? string.Empty;
            product.CategoryId = model.CategoryId;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Products));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleVisibility(int id)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            product.IsHidden = !product.IsHidden;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Products));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            if (!product.IsDeleted)
            {
                product.IsDeleted = true;
                product.IsHidden = true;

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Products));
        }

        // Inventory Management

        [HttpGet]
        public async Task<IActionResult> Restock(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            var model = new AdminRestockViewModel
            {
                Id = product.Id,
                ProductName = product.Name,
                CurrentStock = product.StockQuantity,
                QuantityToAdd = 1
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restock(
            int id, AdminRestockViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            model.ProductName = product.Name;
            model.CurrentStock = product.StockQuantity;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int quantity = model.QuantityToAdd;

            int updatedRows = await _context.Products
                .Where(p => p.Id == id &&
                    !p.IsDeleted &&
                    p.StockQuantity <= int.MaxValue - quantity)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        p => p.StockQuantity,
                        p => p.StockQuantity + quantity));

            if (updatedRows == 0)
            {
                ModelState.AddModelError(
                    nameof(model.QuantityToAdd),
                    "Unable to update stock. The product may have been removed or the stock limit exceeded.");

                return View(model);
            }

            return RedirectToAction(nameof(Products));
        }

        // Price Management

        [HttpGet]
        public async Task<IActionResult> UpdatePrice(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            var model = new AdminPriceViewModel
            {
                Id = product.Id,
                ProductName = product.Name,
                CurrentPrice = product.Price,
                NewPrice = product.Price
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePrice(
            int id, AdminPriceViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            model.ProductName = product.Name;
            model.CurrentPrice = product.Price;

            if (decimal.Round(model.NewPrice, 2) != model.NewPrice)
            {
                ModelState.AddModelError(
                    nameof(model.NewPrice),
                    "Price must have at most two decimal places.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int updatedRows = await _context.Products
                .Where(p => p.Id == id &&
                    !p.IsDeleted &&
                    (p.DiscountPrice == null ||
                     p.DiscountPrice < model.NewPrice))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Price, model.NewPrice));

            if (updatedRows == 0)
            {
                ModelState.AddModelError(
                    nameof(model.NewPrice),
                    "Unable to update price. The product may have been removed or the new price conflicts with an existing discount.");

                return View(model);
            }

            return RedirectToAction(nameof(Products));
        }

        // Discount Management

        [HttpGet]
        public async Task<IActionResult> ManageDiscount(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            var model = new AdminDiscountViewModel
            {
                Id = product.Id,
                ProductName = product.Name,
                CurrentPrice = product.Price,
                HasSavedDiscount = product.DiscountPrice.HasValue,
                DiscountPrice = product.DiscountPrice,
                DiscountStartDate = product.DiscountStartDate,
                DiscountEndDate = product.DiscountEndDate
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageDiscount(
            int id, AdminDiscountViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            model.ProductName = product.Name;
            model.CurrentPrice = product.Price;
            model.HasSavedDiscount = product.DiscountPrice.HasValue;

            if (model.DiscountPrice.HasValue)
            {
                decimal discountPrice = model.DiscountPrice.Value;

                if (discountPrice >= product.Price)
                {
                    ModelState.AddModelError(
                        nameof(model.DiscountPrice),
                        "Discount price must be lower than the base price.");
                }

                if (decimal.Round(discountPrice, 2) != discountPrice)
                {
                    ModelState.AddModelError(
                        nameof(model.DiscountPrice),
                        "Price must have at most two decimal places.");
                }
            }

            if (model.DiscountStartDate.HasValue &&
                model.DiscountEndDate.HasValue)
            {
                var start = model.DiscountStartDate.Value;
                var end = model.DiscountEndDate.Value;

                if (end <= start)
                {
                    ModelState.AddModelError(
                        nameof(model.DiscountEndDate),
                        "End date must be after the start date.");
                }
                else if (end - start > TimeSpan.FromDays(7))
                {
                    ModelState.AddModelError(
                        nameof(model.DiscountEndDate),
                        "A discount cannot last more than seven days.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            decimal discount = model.DiscountPrice!.Value;

            DateTime startUtc = DateTime.SpecifyKind(
                model.DiscountStartDate!.Value,
                DateTimeKind.Utc);

            DateTime endUtc = DateTime.SpecifyKind(
                model.DiscountEndDate!.Value,
                DateTimeKind.Utc);

            int updatedRows = await _context.Products
                .Where(p => p.Id == id &&
                    !p.IsDeleted &&
                    p.Price > discount)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        p => p.DiscountPrice,
                        (decimal?)discount)
                    .SetProperty(
                        p => p.DiscountStartDate,
                        (DateTime?)startUtc)
                    .SetProperty(
                        p => p.DiscountEndDate,
                        (DateTime?)endUtc));

            if (updatedRows == 0)
            {
                ModelState.AddModelError(
                    nameof(model.DiscountPrice),
                    "Unable to save discount. The product may have been removed or its base price changed.");

                return View(model);
            }

            return RedirectToAction(nameof(Products));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveDiscount(int id)
        {
            int updatedRows = await _context.Products
                .Where(p => p.Id == id && !p.IsDeleted)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        p => p.DiscountPrice,
                        (decimal?)null)
                    .SetProperty(
                        p => p.DiscountStartDate,
                        (DateTime?)null)
                    .SetProperty(
                        p => p.DiscountEndDate,
                        (DateTime?)null));

            if (updatedRows == 0)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Products));
        }

        // Category Management

        [HttpGet]
        public async Task<IActionResult> Categories()
        {
            var categories = await _context.Categories
                .Include(c => c.Products)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        [HttpGet]
        public IActionResult CreateCategory()
        {
            return View(new AdminCategoryViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(
            AdminCategoryViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string name = model.Name.Trim();

            bool nameExists = await _context.Categories
                .AnyAsync(c => c.Name.ToLower() == name.ToLower());

            if (nameExists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A category with this name already exists.");

                return View(model);
            }

            var category = new Category
            {
                Name = name
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public async Task<IActionResult> EditCategory(int id)
        {
            var category = await _context.Categories
                .FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            var model = new AdminCategoryViewModel
            {
                Id = category.Id,
                Name = category.Name
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(
            int id, AdminCategoryViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var category = await _context.Categories
                .FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string name = model.Name.Trim();

            bool nameExists = await _context.Categories
                .AnyAsync(c => c.Id != id &&
                    c.Name.ToLower() == name.ToLower());

            if (nameExists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A category with this name already exists.");

                return View(model);
            }

            category.Name = name;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var category = await _context.Categories
                .FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            bool hasProducts = await _context.Products
                .AnyAsync(p => p.CategoryId == id);

            if (hasProducts)
            {
                TempData["ErrorMessage"] =
                    "Cannot delete a category that contains products.";

                return RedirectToAction(nameof(Categories));
            }

            int categoryCount = await _context.Categories
                .CountAsync();

            if (categoryCount <= 4)
            {
                TempData["ErrorMessage"] =
                    "The store must contain at least four categories.";

                return RedirectToAction(nameof(Categories));
            }

            _context.Categories.Remove(category);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return RedirectToAction(nameof(Categories));
        }

        private async Task LoadCategories(
            int? selectedCategoryId = null)
        {
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories, "Id", "Name",
                selectedCategoryId);
        }
    }
}
