using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaStore.Models;

namespace NexaStore.Data
{
    public static class CatalogSeeder
    {
        public static async Task SeedCategoriesAsync(
            ApplicationDbContext context,
            string contentRootPath)
        {
            var path = Path.Combine(
                contentRootPath, "Data", "SeedData", "categories.json");

            var json = await File.ReadAllTextAsync(path);

            var categories = JsonSerializer.Deserialize<List<Category>>(json)
                ?? throw new InvalidOperationException(
                    "Failed to load categories.");

            foreach (var category in categories)
            {
                if (!await context.Categories.AnyAsync(
                    c => c.Name == category.Name))
                {
                    context.Categories.Add(category);
                }
            }

            await context.SaveChangesAsync();
        }

        public static async Task SeedProductsAsync(
            ApplicationDbContext context,
            string contentRootPath)
        {
            var path = Path.Combine(
                contentRootPath, "Data", "SeedData", "products.json");

            var json = await File.ReadAllTextAsync(path);
            using var document = JsonDocument.Parse(json);

            var categories = await context.Categories
                .ToDictionaryAsync(c => c.Name, c => c.Id);

            var existingNames = new HashSet<string>(
                await context.Products
                    .Select(p => p.Name)
                    .ToListAsync(),
                StringComparer.OrdinalIgnoreCase);

            foreach (var item in document.RootElement.EnumerateArray())
            {
                var product = item.Deserialize<Product>()
                    ?? throw new InvalidOperationException(
                        "Failed to read product.");

                var categoryName = item
                    .GetProperty("CategoryName")
                    .GetString();

                if (string.IsNullOrWhiteSpace(product.Name) ||
                    string.IsNullOrWhiteSpace(categoryName))
                {
                    throw new InvalidOperationException(
                        "Product name or category is missing.");
                }

                if (!categories.TryGetValue(
                    categoryName, out int categoryId))
                {
                    throw new InvalidOperationException(
                        $"Unknown category: {categoryName}");
                }

                if (existingNames.Add(product.Name))
                {
                    product.CategoryId = categoryId;
                    context.Products.Add(product);
                }
            }

            await context.SaveChangesAsync();
        }
    }
}