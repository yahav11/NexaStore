using System.Globalization;
using System.Text.RegularExpressions;
using NexaStore.ViewModels;

namespace NexaStore.Services
{
    public class AiProductValidationService
    {
        // Only features explicitly represented in this catalog; absence is not proof of support.
        private static readonly (string Request, string Catalog)[] FeatureChecks =
        {
            (@"\b(?:ANC|(?:active\s+)?noise[-\s]+cancell?ation|noise[-\s]+cancell?ing)\b",
             @"\b(?:ANC|active\s+noise\s+cancell?ation)\b"),
            (@"\bBluetooth\b", @"\bBluetooth\b"),
            (@"\bUSB[-\s]?C\b", @"\bUSB[-\s]?C\b"),
            (@"\bOLED\b", @"\bOLED\b")
        };

        public bool ResolveNamedProductInformation(
            GroqResponseViewModel aiResponse,
            string question,
            List<AiProductViewModel> originalCatalog)
        {
            // Exact factual forms only: never turn a recommendation or comparison into a lookup.
            var match = Regex.Match(question.Trim(),
                @"^(?:is\s+(?<name>.+?)\s+(?:available|in\s+stock)|what\s+is\s+the\s+(?:stock(?:\s+and\s+price)?|price(?:\s+and\s+stock)?|cost)\s+of\s+(?<name>.+?))\s*\??$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            if (!match.Success) return false;

            string name = match.Groups["name"].Value.Trim();
            var products = originalCatalog.Where(product =>
                string.Equals(product.Name, name, StringComparison.OrdinalIgnoreCase))
                .Take(2)
                .ToList();

            // Do not guess partial or ambiguous names. IDs still pass the normal DB requery.
            if (products.Count != 1) return false;

            aiResponse.ProductIds = new List<int> { products[0].Id };
            aiResponse.IsInformation = true;
            aiResponse.IsComparison = false;
            aiResponse.MinBudget = null;
            aiResponse.MaxBudget = null;
            aiResponse.RequestedCategory = null;
            aiResponse.InformationMissing = false;
            return true;
        }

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

            // A model-supplied mode must not bypass stock checks on a purchase request.
            bool asksComparison = Regex.IsMatch(question,
                @"\b(compare|comparison|versus|vs|which\s+(?:one\s+)?is\s+better|differences?\s+between)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            bool asksRecommendation = Regex.IsMatch(question,
                @"\b(recommend|suggest|best|buy|purchase|looking for|find me|need a|want a)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            bool asksInformation = Regex.IsMatch(question,
                @"\b(price|cost|stock|availability|available|specifications?|specs|features?|does|supports?|tell me about|how much)\b|\b(?:what|how)\b.*\b(?:RAM|memory|storage|refresh|Bluetooth|USB|noise)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            aiResponse.IsComparison = aiResponse.IsComparison && asksComparison;
            aiResponse.IsInformation = aiResponse.IsInformation && asksInformation &&
                !asksRecommendation && !asksComparison;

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
                    p => p.Id == productId);

                if (product == null)
                {
                    continue;
                }

                if (!aiResponse.IsInformation && !aiResponse.IsComparison &&
                    product.StockQuantity < 1)
                {
                    continue;
                }

                if (aiResponse.IsInformation)
                {
                    aiResponse.InformationMissing |= HasMissingRequestedSpecification(
                        question, product.Specifications);
                    validatedProducts.Add(product);
                    if (validatedProducts.Count == maxProducts) break;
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

                if (aiResponse.IsComparison)
                {
                    aiResponse.InformationMissing |= HasMissingRequestedSpecification(
                        question, product.Specifications) ||
                        string.IsNullOrWhiteSpace(product.Specifications);
                    validatedProducts.Add(product);
                    if (validatedProducts.Count == maxProducts) break;
                    continue;
                }

                if (!MeetsExplicitMinimumSpecifications(
                    question, product.Specifications, out bool informationMissing))
                {
                    missingSpecifications |= informationMissing;
                    continue;
                }

                if (!MeetsExplicitFeatures(question, product.Specifications, out informationMissing))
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

        private static bool MeetsExplicitFeatures(
            string question, string specifications, out bool informationMissing)
        {
            informationMissing = false;
            foreach (var feature in FeatureChecks)
            {
                if (!Regex.IsMatch(question, feature.Request, RegexOptions.IgnoreCase)) continue;

                string excluded = @"\b(?:without|no|not|lacking)\s+(?:" + feature.Request + ")";
                bool wantsAbsent = Regex.IsMatch(question, excluded, RegexOptions.IgnoreCase);
                bool explicitlyAbsent = Regex.IsMatch(specifications, excluded, RegexOptions.IgnoreCase);
                bool explicitlyPresent = Regex.IsMatch(specifications, feature.Catalog,
                    RegexOptions.IgnoreCase) && !explicitlyAbsent;

                if (wantsAbsent ? !explicitlyAbsent : !explicitlyPresent)
                {
                    informationMissing = !explicitlyAbsent && !explicitlyPresent;
                    return false;
                }
            }
            return true;
        }

        private static bool HasMissingRequestedSpecification(string question, string specifications)
        {
            var numericFields = new (string Request, string Catalog)[]
            {
                (@"\b(RAM|memory)\b", @"\d+(?:\.\d+)?\s*(GB|TB)\s+(RAM|(?:unified\s+)?memory)\b"),
                (@"\b(storage|SSD)\b", @"\d+(?:\.\d+)?\s*(GB|TB)\s+(storage|SSD)\b"),
                (@"\b(refresh|Hz)\b", @"\d+(?:\.\d+)?\s*Hz\b")
            };
            return numericFields.Concat(FeatureChecks).Any(field =>
                Regex.IsMatch(question, field.Request, RegexOptions.IgnoreCase) &&
                !Regex.IsMatch(specifications, field.Catalog, RegexOptions.IgnoreCase)) ||
                (Regex.IsMatch(question, @"\b(specifications?|specs|features?)\b", RegexOptions.IgnoreCase) &&
                 (string.IsNullOrWhiteSpace(specifications) ||
                  specifications.Contains("pending verification", StringComparison.OrdinalIgnoreCase)));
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
            // Normalize a second common word order without introducing a language parser.
            question = Regex.Replace(question,
                @"\b(?<field>RAM|memory|storage|SSD|refresh rate)\s*(?:of|:)?\s*(?<bound>at least|minimum(?: of)?)\s+(?<amount>\d+(?:\.\d+)?)\s*(?<unit>GB|TB|Hz)\b",
                "${bound} ${amount} ${unit} ${field}", RegexOptions.IgnoreCase);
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
