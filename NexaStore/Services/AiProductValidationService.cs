using System.Globalization;
using System.Text.RegularExpressions;
using NexaStore.ViewModels;

namespace NexaStore.Services
{
    public class AiProductValidationService
    {
        public List<int> GetAllowedProductIds(
            GroqResponseViewModel aiResponse,
            List<AiProductViewModel> originalCatalog)
        {
            if (aiResponse.ProductIds == null)
            {
                return new List<int>();
            }

            var allowedIds = originalCatalog
                .Select(p => p.Id)
                .ToHashSet();

            return aiResponse.ProductIds
                .Where(id => allowedIds.Contains(id))
                .Distinct()
                .ToList();
        }

        public List<AiProductViewModel> ValidateProducts(
            GroqResponseViewModel aiResponse,
            List<AiProductViewModel> availableProducts,
            string question,
            List<AiProductViewModel> originalCatalog)
        {
            var validatedProducts = new List<AiProductViewModel>();

            int maxProducts = aiResponse.IsComparison ? 2 : 3;
            bool missingSpecifications = false;

            // Only recognize literal catalog categories (including their singular form).
            var requestedCategories = originalCatalog
                .Select(p => p.CategoryName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(name => Regex.IsMatch(question,
                    @"\b" + Regex.Escape(name.TrimEnd('s', 'S')) + @"s?\b",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                .ToList();

            if (aiResponse.MinBudget.HasValue &&
                aiResponse.MinBudget.Value < 0)
            {
                return validatedProducts;
            }

            if (aiResponse.MaxBudget.HasValue &&
                aiResponse.MaxBudget.Value < 0)
            {
                return validatedProducts;
            }

            if (aiResponse.MinBudget.HasValue &&
                aiResponse.MaxBudget.HasValue &&
                aiResponse.MinBudget.Value >
                aiResponse.MaxBudget.Value)
            {
                return validatedProducts;
            }

            if (aiResponse.ProductIds == null)
            {
                return validatedProducts;
            }

            foreach (int productId in aiResponse.ProductIds.Distinct())
            {
                var product = availableProducts.FirstOrDefault(
                    p => p.Id == productId &&
                         p.StockQuantity > 0);

                if (product == null)
                {
                    continue;
                }

                if (aiResponse.MaxBudget.HasValue &&
                    product.CurrentPrice > aiResponse.MaxBudget.Value)
                {
                    continue;
                }

                if (aiResponse.MinBudget.HasValue &&
                    product.CurrentPrice < aiResponse.MinBudget.Value)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(
                    aiResponse.RequestedCategory) &&
                    !string.Equals(
                        product.CategoryName,
                        aiResponse.RequestedCategory.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (requestedCategories.Count == 1 &&
                    !string.Equals(product.CategoryName, requestedCategories[0],
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!MeetsExplicitBudgets(question, product.CurrentPrice))
                {
                    continue;
                }

                if (!MeetsExplicitMinimumSpecifications(
                    question, product.Specifications, out bool informationMissing))
                {
                    missingSpecifications |= informationMissing;
                    continue;
                }

                validatedProducts.Add(product);

                if (validatedProducts.Count == maxProducts)
                {
                    break;
                }
            }

            if (aiResponse.IsComparison &&
                validatedProducts.Count != 2)
            {
                validatedProducts.Clear();
            }

            if (validatedProducts.Count == 0 && missingSpecifications)
            {
                aiResponse.InformationMissing = true;
            }

            return validatedProducts;
        }

        // Deliberately limited to explicit English numeric bounds, not general NLP.
        private static bool MeetsExplicitBudgets(string question, decimal price)
        {
            const string pattern = @"\b(?<bound>under|below|less than|at most|up to|over|above|more than|at least)\s*[₪$]?\s*(?<amount>\d+(?:,\d{3})*(?:\.\d+)?)(?![\d.,]|\s*(?:GB|TB|Hz|MHz|GHz|inches?|mAh|hours?)\b)\b";

            foreach (Match bound in Regex.Matches(question, pattern,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                if (!decimal.TryParse(bound.Groups["amount"].Value,
                    NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
                {
                    return false;
                }

                bool matches = bound.Groups["bound"].Value.ToLowerInvariant() switch
                {
                    "under" or "below" or "less than" => price < amount,
                    "at most" or "up to" => price <= amount,
                    "over" or "above" or "more than" => price > amount,
                    "at least" => price >= amount,
                    _ => false
                };

                if (!matches)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool MeetsExplicitMinimumSpecifications(
            string question, string specifications, out bool informationMissing)
        {
            informationMissing = false;
            // Match only numeric minima and the lecturer's 'with 16 GB RAM' format.
            const string pattern = @"\b(?:at least|minimum(?: of)?|with)\s+(?<amount>\d+(?:\.\d+)?)\s*(?:(?<unit>GB|TB)\s+(?<field>RAM|(?:unified\s+)?memory|storage|SSD)\b|(?<hz>Hz)\b)";

            foreach (Match requirement in Regex.Matches(question, pattern,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                bool refreshRate = requirement.Groups["hz"].Success;
                string field = requirement.Groups["field"].Value;
                string catalogPattern = refreshRate
                    ? @"(?<amount>\d+(?:\.\d+)?)\s*Hz\b"
                    : @"(?<amount>\d+(?:\.\d+)?)\s*(?<unit>GB|TB)\s+" +
                      (field.Equals("storage", StringComparison.OrdinalIgnoreCase) ||
                       field.Equals("SSD", StringComparison.OrdinalIgnoreCase)
                        ? @"(?:storage|SSD)\b"
                        : @"(?:RAM|(?:unified\s+)?memory)\b");

                var actual = Regex.Match(specifications, catalogPattern,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

                if (!actual.Success ||
                    !decimal.TryParse(requirement.Groups["amount"].Value,
                        NumberStyles.Number, CultureInfo.InvariantCulture, out decimal minimum) ||
                    !decimal.TryParse(actual.Groups["amount"].Value,
                        NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
                {
                    informationMissing = true;
                    // Unknown specifications cannot substantiate a recommendation.
                    return false;
                }

                // GB/TB use decimal capacity units; Hz is already in a common unit.
                if (requirement.Groups["unit"].Value.Equals("TB", StringComparison.OrdinalIgnoreCase))
                {
                    if (minimum > decimal.MaxValue / 1000) return false;
                    minimum *= 1000;
                }
                if (actual.Groups["unit"].Value.Equals("TB", StringComparison.OrdinalIgnoreCase))
                {
                    if (value > decimal.MaxValue / 1000) return false;
                    value *= 1000;
                }
                if (value < minimum)
                {
                    return false;
                }
            }

            return true;
        }
    }
}