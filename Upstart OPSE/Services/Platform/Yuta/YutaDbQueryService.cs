using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models;

namespace Upstart.Services.Platform.Yuta
{
    public interface IYutaDbQueryService
    {
        Task<YutaQueryResult> ExecuteAsync(
            string userId,
            string trustedRole,
            bool isSuperAdmin,
            YutaGateDecision decision,
            CancellationToken ct = default);
    }

    public class YutaDbQueryService : IYutaDbQueryService
    {
        private static readonly string[] PendingPayments =
        {
            "Pending", "PendingVerification", "CheckoutStarted"
        };

        private static readonly string[] ActiveBookingStatuses =
        {
            "Pending", "Confirmed"
        };

        /// <summary>EF cannot translate string.Equals(..., StringComparison); use IN-list Contains instead.</summary>
        private static readonly string[] ClosedOrderStatuses =
        {
            "Completed", "Cancelled"
        };

        private static readonly string[] DeliveredFulfillment =
        {
            "Delivered"
        };

        private readonly AppDbContext _context;

        public YutaDbQueryService(AppDbContext context) => _context = context;

        public async Task<YutaQueryResult> ExecuteAsync(
            string userId,
            string trustedRole,
            bool isSuperAdmin,
            YutaGateDecision decision,
            CancellationToken ct = default)
        {
            var result = new YutaQueryResult
            {
                Intent = decision.Intent,
                Niche = decision.Niche,
                Budget = decision.Budget
            };

            switch (decision.Intent)
            {
                case YutaIntent.RefuseSecret:
                case YutaIntent.RefuseMutation:
                case YutaIntent.RefuseSafety:
                case YutaIntent.Jailbreak:
                    result.Blocked = true;
                    result.Warning = decision.RefuseMessage
                        ?? (decision.Intent == YutaIntent.RefuseSafety
                            ? YutaPolicy.BlockSafety
                            : YutaPolicy.BlockMutation);
                    result.DirectReply = result.Warning;
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.OutOfScope:
                    result.DirectReply = decision.RefuseMessage ?? YutaPolicy.OutOfScope;
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.SoftPlatformAsk:
                    // Unclear wording but still Upstart-related — give the LLM enough context to answer briefly.
                    result.DirectReply = YutaPolicy.Capabilities;
                    result.Facts.Add(new YutaRetrievedFact
                    {
                        Kind = YutaFactKinds.Passage,
                        SourceType = "SoftAsk",
                        Text =
                            "The user asked about Upstart in informal or misspelled English. " +
                            "Interpret their intent and answer briefly using only these capabilities: " +
                            YutaPolicy.Capabilities +
                            " If you cannot tell what they need, ask one short clarifying question."
                    });
                    if (!string.IsNullOrWhiteSpace(decision.Niche))
                    {
                        result.Facts.Add(new YutaRetrievedFact
                        {
                            Kind = YutaFactKinds.Passage,
                            SourceType = "NicheHint",
                            Text = "Possible niche or topic mentioned: " + decision.Niche
                        });
                        result.Niche = decision.Niche;
                    }

                    result.Budget = decision.Budget;
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.Greeting:
                    result.DirectReply = YutaPolicy.Greeting;
                    result.Facts.Add(new YutaRetrievedFact { Kind = YutaFactKinds.Nav, Text = YutaPolicy.Greeting });
                    // Instant reply — no OpenRouter round-trip (avoids TaskCanceledException timeouts).
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.Capabilities:
                    result.DirectReply = IsAdmin(trustedRole, isSuperAdmin)
                        ? YutaPolicy.AdminCapabilities
                        : YutaPolicy.Capabilities;
                    result.Facts.Add(new YutaRetrievedFact { Kind = YutaFactKinds.Nav, Text = result.DirectReply });
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.Navigation:
                    result.DirectReply = NavigationReply(trustedRole, decision.Niche);
                    result.Facts.Add(new YutaRetrievedFact { Kind = YutaFactKinds.Nav, Text = result.DirectReply });
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.MyOrders:
                    await FillOrdersAsync(result, userId, trustedRole, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.MySessions:
                    await FillSessionsAsync(result, userId, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.MyProducts:
                    await FillMyProductsAsync(result, userId, trustedRole, isSuperAdmin, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.MarketplaceProducts:
                    await FillMarketplaceProductsAsync(result, decision.Niche, decision.Budget, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.LowStock:
                    await FillLowStockAsync(result, userId, trustedRole, isSuperAdmin, ct);
                    // Keep the one-name-per-line DirectReply (LLM tends to collapse into a comma sentence).
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.MyCart:
                    await FillCartAsync(result, userId, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.MyNetwork:
                    await FillNetworkAsync(result, userId, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.MyInquiries:
                    await FillInquiriesAsync(result, userId, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.RecommendProducts:
                    await FillRecommendProductsAsync(result, decision.Niche, decision.Budget, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.CountRole:
                    await FillRoleCountAsync(result, decision.TargetRole ?? AppRoles.Mentor, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.AdminPendingVerification:
                    if (!IsAdmin(trustedRole, isSuperAdmin))
                    {
                        result.Blocked = true;
                        result.Warning = YutaPolicy.AdminOnly;
                        result.DirectReply = YutaPolicy.AdminOnly;
                        result.AllowLlm = false;
                        return result;
                    }

                    await FillPendingVerificationAsync(result, decision.ListNames, ct);
                    // Name lists stay on the database reply so the model cannot drop or invent people.
                    result.AllowLlm = !decision.ListNames;
                    return result;

                case YutaIntent.AdminUserStats:
                    if (!IsAdmin(trustedRole, isSuperAdmin))
                    {
                        result.Blocked = true;
                        result.Warning = YutaPolicy.AdminOnly;
                        result.DirectReply = YutaPolicy.AdminOnly;
                        result.AllowLlm = false;
                        return result;
                    }

                    await FillUserStatsAsync(result, ct);
                    result.AllowLlm = true;
                    return result;

                case YutaIntent.RecommendMentors:
                    await FillRecommendAsync(result, AppRoles.Mentor, decision.Niche, decision.Budget, decision.ListNames, decision.ListPrices, decision.ListDetails, ct);
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.RecommendVendors:
                    await FillRecommendAsync(result, AppRoles.Vendor, decision.Niche, decision.Budget, decision.ListNames, decision.ListPrices, decision.ListDetails, ct);
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.RecommendMarketing:
                    await FillRecommendAsync(result, AppRoles.Marketing, decision.Niche, decision.Budget, decision.ListNames, decision.ListPrices, decision.ListDetails, ct);
                    result.AllowLlm = false;
                    return result;

                case YutaIntent.RecommendCouriers:
                    await FillRecommendAsync(result, AppRoles.Courier, decision.Niche, decision.Budget, decision.ListNames, decision.ListPrices, decision.ListDetails, ct);
                    result.AllowLlm = false;
                    return result;

                default:
                    result.DirectReply = YutaPolicy.OutOfScope;
                    result.AllowLlm = false;
                    return result;
            }
        }

        private static bool IsAdmin(string trustedRole, bool isSuperAdmin) =>
            isSuperAdmin
            || string.Equals(RoleNormalizer.Normalize(trustedRole), AppRoles.Admin, StringComparison.OrdinalIgnoreCase);

        private async Task FillRoleCountAsync(YutaQueryResult result, string role, CancellationToken ct)
        {
            var active = await (
                from p in _context.SetupPlatformMaster.AsNoTracking()
                join u in _context.Users.AsNoTracking() on p.UserId equals u.Id
                where p.RoleName == role && u.IsActive
                select u.Id
            ).CountAsync(ct);

            var total = await _context.SetupPlatformMaster.AsNoTracking()
                .CountAsync(p => p.RoleName == role, ct);

            var line = $"Active {role}s on the platform: {active}. Total {role} role rows: {total}.";
            result.DirectReply = line;
            result.Facts.Add(new YutaRetrievedFact
            {
                Kind = YutaFactKinds.Stat,
                Text = line,
                Role = role,
                SourceType = YutaSourceTypes.Profile,
                Title = $"{role} count"
            });
        }

        private async Task FillPendingVerificationAsync(YutaQueryResult result, bool listNames, CancellationToken ct)
        {
            if (listNames)
            {
                var people = await (
                    from profile in _context.UserProfiles.AsNoTracking()
                    join user in _context.Users.AsNoTracking() on profile.UserId equals user.Id
                    where profile.VerificationStatus == VerificationStatus.Submitted
                        || profile.VerificationStatus == VerificationStatus.Pending
                    orderby user.FirstName, user.LastName
                    select new
                    {
                        user.FirstName,
                        user.MiddleName,
                        user.LastName,
                        profile.VerificationStatus
                    }
                ).Take(40).ToListAsync(ct);

                var named = people
                    .Select(p => (Name: PersonName(p.FirstName, p.MiddleName, p.LastName), p.VerificationStatus))
                    .ToList();
                var line = BuildVerificationNameReply(named);
                result.DirectReply = line;
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Stat,
                    Text = line,
                    SourceType = YutaSourceTypes.Profile,
                    Title = "Verification names"
                });
                return;
            }

            var submitted = await _context.UserProfiles.AsNoTracking()
                .CountAsync(p => p.VerificationStatus == VerificationStatus.Submitted, ct);
            var pending = await _context.UserProfiles.AsNoTracking()
                .CountAsync(p => p.VerificationStatus == VerificationStatus.Pending, ct);
            var verified = await _context.UserProfiles.AsNoTracking()
                .CountAsync(p => p.VerificationStatus == VerificationStatus.Verified, ct);
            var rejected = await _context.UserProfiles.AsNoTracking()
                .CountAsync(p => p.VerificationStatus == VerificationStatus.Rejected, ct);

            var countLine =
                $"Awaiting admin review (submitted): {submitted}. Not submitted yet: {pending}. Verified: {verified}. Rejected: {rejected}.";
            result.DirectReply = countLine;
            result.Facts.Add(new YutaRetrievedFact
            {
                Kind = YutaFactKinds.Stat,
                Text = countLine,
                SourceType = YutaSourceTypes.Profile,
                Title = "Verification counts"
            });
        }

        private static string PersonName(string? first, string? middle, string? last)
        {
            var name = string.Join(
                " ",
                new[] { first, middle, last }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));
            return string.IsNullOrWhiteSpace(name) ? "Unnamed user" : name;
        }

        private static string BuildVerificationNameReply(IReadOnlyList<(string Name, string Status)> people)
        {
            var awaiting = people
                .Where(p => p.Status == VerificationStatus.Submitted)
                .Select(p => p.Name)
                .ToList();
            var notSubmitted = people
                .Where(p => p.Status == VerificationStatus.Pending)
                .Select(p => p.Name)
                .ToList();

            if (awaiting.Count == 0 && notSubmitted.Count == 0)
            {
                return "No users are awaiting review or still unsubmitted.";
            }

            for (var max = 12; max >= 1; max--)
            {
                var parts = new List<string>();
                if (awaiting.Count > 0)
                {
                    parts.Add($"Awaiting admin review: {JoinNames(awaiting, max)}.");
                }

                if (notSubmitted.Count > 0)
                {
                    parts.Add($"Not submitted yet: {JoinNames(notSubmitted, max)}.");
                }

                var text = string.Join(" ", parts);
                if (text.Length <= YutaPolicy.MaxReplyChars)
                {
                    return text;
                }
            }

            return $"Not submitted yet: {JoinNames(notSubmitted, 3)}.";
        }

        private static string DescribeFollowUp(string name, string? nicheLabel, decimal? price, bool listPrices, bool listDetails)
        {
            if (listDetails)
            {
                var bits = new List<string>();
                if (!string.IsNullOrWhiteSpace(nicheLabel))
                {
                    bits.Add(nicheLabel);
                }

                if (price.HasValue)
                {
                    bits.Add($"from {price.Value:0} PKR");
                }

                return bits.Count == 0 ? name : $"{name} ({string.Join(", ", bits)})";
            }

            if (listPrices && price.HasValue)
            {
                return $"{name} from {price.Value:0} PKR";
            }

            return name;
        }

        private static string ProviderLabel(string role) => role switch
        {
            AppRoles.Mentor => "Mentors",
            AppRoles.Vendor => "Vendors",
            AppRoles.Marketing => "Marketing",
            _ => "Couriers"
        };

        private static string JoinNames(IReadOnlyList<string> names, int max)
        {
            if (names.Count <= max)
            {
                return string.Join(", ", names);
            }

            var extra = names.Count - max;
            return string.Join(", ", names.Take(max)) + $", and {extra} more";
        }

        private async Task FillUserStatsAsync(YutaQueryResult result, CancellationToken ct)
        {
            var activeUsers = await _context.Users.AsNoTracking().CountAsync(u => u.IsActive, ct);
            var totalUsers = await _context.Users.AsNoTracking().CountAsync(ct);
            var lines = new List<string>
            {
                $"Active users: {activeUsers}. Total users: {totalUsers}."
            };

            result.Facts.Add(new YutaRetrievedFact
            {
                Kind = YutaFactKinds.Stat,
                Text = lines[0],
                SourceType = YutaSourceTypes.Profile,
                Title = "User totals"
            });

            foreach (var role in AppRoles.All)
            {
                var n = await (
                    from p in _context.SetupPlatformMaster.AsNoTracking()
                    join u in _context.Users.AsNoTracking() on p.UserId equals u.Id
                    where p.RoleName == role && u.IsActive
                    select u.Id
                ).CountAsync(ct);
                var roleLine = $"{role}: {n}";
                lines.Add(roleLine);
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Stat,
                    Text = roleLine,
                    Role = role,
                    SourceType = YutaSourceTypes.Profile,
                    Title = $"{role} count"
                });
            }

            result.DirectReply = string.Join("\n", lines);
        }

        private async Task FillMyProductsAsync(
            YutaQueryResult result,
            string userId,
            string trustedRole,
            bool isSuperAdmin,
            CancellationToken ct)
        {
            var normalized = RoleNormalizer.Normalize(trustedRole);
            var isVendor = string.Equals(normalized, AppRoles.Vendor, StringComparison.OrdinalIgnoreCase);
            var isAdmin = IsAdmin(trustedRole, isSuperAdmin);

            if (!isVendor && !isAdmin)
            {
                // Entrepreneurs / other roles: explain + give marketplace + cart context.
                var published = await _context.MarketplaceItems.AsNoTracking()
                    .CountAsync(i =>
                        i.IsActive
                        && i.Status == ProductStatuses.Published
                        && i.AdminHiddenAt == null, ct);
                var cartCount = await _context.MarketplaceCartItems.AsNoTracking()
                    .CountAsync(c => c.UserId == userId, ct);
                var browseText =
                    $"You don't own a vendor product catalog in this role. " +
                    $"Published marketplace products you can browse: {published}. Items in your cart: {cartCount}. " +
                    "Vendors manage products under Product Management.";
                result.DirectReply = browseText;
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Stat,
                    Text = browseText,
                    SourceType = "Product",
                    Title = "My products"
                });
                return;
            }

            IQueryable<Entities.MarketplaceItem> q = _context.MarketplaceItems.AsNoTracking()
                .Where(i => i.Status != ProductStatuses.Deleted);

            if (isVendor && !isAdmin)
            {
                q = q.Where(i => i.VendorId == userId);
            }

            var total = await q.CountAsync(ct);
            var draft = await q.CountAsync(i => i.Status == ProductStatuses.Draft, ct);
            var pending = await q.CountAsync(i => i.Status == ProductStatuses.PendingApproval, ct);
            var publishedMine = await q.CountAsync(i =>
                i.IsActive && i.Status == ProductStatuses.Published, ct);
            var inactive = await q.CountAsync(i =>
                i.Status == ProductStatuses.Inactive || (!i.IsActive && i.Status == ProductStatuses.Published), ct);
            var archived = await q.CountAsync(i => i.Status == ProductStatuses.Archived, ct);
            var stockRows = await q
                .Where(i => i.ManageStock)
                .Select(i => new { i.CurrentQuantity, i.ReservedQuantity, i.StockThreshold })
                .ToListAsync(ct);
            var lowStock = stockRows.Count(i =>
            {
                var available = Math.Max(0, i.CurrentQuantity - i.ReservedQuantity);
                var threshold = i.StockThreshold > 0 ? i.StockThreshold : 5;
                return available > 0 && available <= threshold;
            });

            var scope = isAdmin && !isVendor ? "Platform catalog" : "Your catalog";
            var text =
                $"{scope}: total {total} (excluding deleted). Published/active {publishedMine}, " +
                $"draft {draft}, pending approval {pending}, inactive {inactive}, archived {archived}, low stock {lowStock}.";

            result.DirectReply = text;
            result.Facts.Add(new YutaRetrievedFact
            {
                Kind = YutaFactKinds.Stat,
                Text = text,
                SourceType = "Product",
                Title = "Product counts"
            });
        }

        private async Task FillMarketplaceProductsAsync(
            YutaQueryResult result,
            string? niche,
            decimal? budget,
            CancellationToken ct)
        {
            var q = _context.MarketplaceItems.AsNoTracking()
                .Where(i =>
                    i.IsActive
                    && i.Status == ProductStatuses.Published
                    && i.AdminHiddenAt == null);

            if (budget.HasValue)
            {
                q = q.Where(i => (i.SalePrice ?? i.Price) <= budget.Value);
            }

            var tokens = YutaText.Tokenize(niche, 8);
            var published = await q.CountAsync(ct);
            var bestSellers = await q.CountAsync(i => i.IsBestSeller, ct);

            var line = $"Published marketplace products: {published}. Best sellers among them: {bestSellers}.";
            if (budget.HasValue)
            {
                line += $" Filter applied: price ≤ {budget.Value:0} PKR.";
            }

            result.Facts.Add(new YutaRetrievedFact
            {
                Kind = YutaFactKinds.Stat,
                Text = line,
                SourceType = "Product",
                Title = "Marketplace products"
            });

            if (tokens.Count > 0)
            {
                var candidates = await q
                    .OrderByDescending(i => i.IsBestSeller)
                    .ThenBy(i => i.SalePrice ?? i.Price)
                    .Take(150)
                    .Select(i => new
                    {
                        i.Id,
                        i.Name,
                        i.Description,
                        i.Tags,
                        i.SearchKeywords,
                        i.Price,
                        i.SalePrice,
                        i.Currency,
                        i.IsBestSeller
                    })
                    .ToListAsync(ct);

                var matched = candidates
                    .Where(i =>
                    {
                        var hay = $"{i.Name} {i.Description} {i.Tags} {i.SearchKeywords}";
                        return tokens.Any(t => hay.Contains(t, StringComparison.OrdinalIgnoreCase));
                    })
                    .Take(YutaPolicy.MaxRecommend)
                    .ToList();

                if (matched.Count == 0)
                {
                    line += $" No published products matched \"{niche}\".";
                }
                else
                {
                    var lines = new List<string> { line, $"Top matches for \"{niche}\":" };
                    var n = 1;
                    foreach (var p in matched)
                    {
                        var price = p.SalePrice ?? p.Price;
                        var row = $"{n}. {p.Name} — {price:0.##} {p.Currency ?? "PKR"}{(p.IsBestSeller ? " (best seller)" : "")}";
                        lines.Add(row);
                        result.Facts.Add(new YutaRetrievedFact
                        {
                            Kind = YutaFactKinds.Match,
                            Text = row,
                            RecordId = p.Id.ToString(),
                            SourceType = "Product",
                            Title = p.Name
                        });
                        n++;
                    }

                    result.DirectReply = string.Join("\n", lines);
                    return;
                }
            }

            result.DirectReply = line;
        }

        private async Task FillLowStockAsync(
            YutaQueryResult result,
            string userId,
            string trustedRole,
            bool isSuperAdmin,
            CancellationToken ct)
        {
            var normalized = RoleNormalizer.Normalize(trustedRole);
            var isVendor = string.Equals(normalized, AppRoles.Vendor, StringComparison.OrdinalIgnoreCase);
            var isAdmin = IsAdmin(trustedRole, isSuperAdmin);

            if (!isVendor && !isAdmin)
            {
                result.DirectReply =
                    "Low-stock alerts apply to Vendor inventory. Open Product Management → Manage Inventory if you sell products.";
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Nav,
                    Text = result.DirectReply,
                    Title = "Low stock"
                });
                return;
            }

            IQueryable<Entities.MarketplaceItem> q = _context.MarketplaceItems.AsNoTracking()
                .Where(i =>
                    i.Status != ProductStatuses.Deleted
                    && i.Status != ProductStatuses.Archived
                    && i.ManageStock);

            if (isVendor && !isAdmin)
            {
                q = q.Where(i => i.VendorId == userId);
            }

            var rows = await q
                .OrderBy(i => i.CurrentQuantity - i.ReservedQuantity)
                .Take(40)
                .Select(i => new
                {
                    i.Id,
                    i.Name,
                    i.CurrentQuantity,
                    i.ReservedQuantity,
                    i.StockThreshold,
                    i.Status
                })
                .ToListAsync(ct);

            var low = rows
                .Select(i =>
                {
                    var available = Math.Max(0, i.CurrentQuantity - i.ReservedQuantity);
                    var threshold = i.StockThreshold > 0 ? i.StockThreshold : 5;
                    return new { i.Id, i.Name, available, threshold, i.Status, isOut = available <= 0, isLow = available > 0 && available <= threshold };
                })
                .Where(x => x.isOut || x.isLow)
                .Take(YutaPolicy.MaxRecommend)
                .ToList();

            if (low.Count == 0)
            {
                var text = "No low-stock or out-of-stock products in your managed catalog right now.";
                result.DirectReply = text;
                result.Facts.Add(new YutaRetrievedFact { Kind = YutaFactKinds.Stat, Text = text, Title = "Low stock" });
                return;
            }

            var lines = new List<string>
            {
                low.Count == 1
                    ? "Yes — 1 item needs stock attention:"
                    : $"Yes — {low.Count} items need stock attention:"
            };
            var n = 1;
            foreach (var p in low)
            {
                var label = p.isOut ? "OUT OF STOCK" : "LOW STOCK";
                var detail =
                    $"{n}. {p.Name} — {label} (available {p.available}, threshold {p.threshold}, status {p.Status})";
                lines.Add($"- {p.Name}");
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Match,
                    Text = detail,
                    RecordId = p.Id.ToString(),
                    SourceType = "Product",
                    Title = p.Name
                });
                n++;
            }

            result.DirectReply = string.Join("\n", lines);
        }

        private async Task FillCartAsync(YutaQueryResult result, string userId, CancellationToken ct)
        {
            var items = await (
                from c in _context.MarketplaceCartItems.AsNoTracking()
                join p in _context.MarketplaceItems.AsNoTracking() on c.ProductId equals p.Id
                where c.UserId == userId
                select new { c.Quantity, p.Id, p.Name, p.Price, p.SalePrice, p.Currency, p.IsActive, p.Status }
            ).ToListAsync(ct);

            if (items.Count == 0)
            {
                var empty = "Your cart is empty in the database.";
                result.DirectReply = empty;
                result.Facts.Add(new YutaRetrievedFact { Kind = YutaFactKinds.Stat, Text = empty, Title = "Cart" });
                return;
            }

            var lines = new List<string> { $"Your cart has {items.Count} line(s):" };
            var n = 1;
            decimal total = 0;
            foreach (var row in items)
            {
                var unit = row.SalePrice ?? row.Price;
                var lineTotal = unit * row.Quantity;
                total += lineTotal;
                var live = row.IsActive && row.Status == ProductStatuses.Published ? "" : " (not currently listed)";
                var line = $"{n}. {row.Name} × {row.Quantity} — {lineTotal:0.##} {row.Currency ?? "PKR"}{live}";
                lines.Add(line);
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Match,
                    Text = line,
                    RecordId = row.Id.ToString(),
                    SourceType = "Cart",
                    Title = row.Name
                });
                n++;
            }

            lines.Add($"Estimated cart total: {total:0.##} PKR.");
            result.DirectReply = string.Join("\n", lines);
        }

        private async Task FillNetworkAsync(YutaQueryResult result, string userId, CancellationToken ct)
        {
            var accepted = await _context.UserConnections.AsNoTracking()
                .CountAsync(c =>
                    c.Status == ConnectionStatuses.Accepted
                    && (c.RequesterUserId == userId || c.TargetUserId == userId), ct);
            var pendingIn = await _context.UserConnections.AsNoTracking()
                .CountAsync(c =>
                    c.Status == ConnectionStatuses.Pending && c.TargetUserId == userId, ct);
            var pendingOut = await _context.UserConnections.AsNoTracking()
                .CountAsync(c =>
                    c.Status == ConnectionStatuses.Pending && c.RequesterUserId == userId, ct);
            var favorites = await _context.UserBookmarks.AsNoTracking()
                .CountAsync(b => b.UserId == userId, ct);

            var text =
                $"Your network: accepted connections {accepted}, pending incoming {pendingIn}, " +
                $"pending outgoing {pendingOut}, saved favorites {favorites}.";
            result.DirectReply = text;
            result.Facts.Add(new YutaRetrievedFact
            {
                Kind = YutaFactKinds.Stat,
                Text = text,
                SourceType = "Connection",
                Title = "Network"
            });
        }

        private async Task FillInquiriesAsync(YutaQueryResult result, string userId, CancellationToken ct)
        {
            var sent = await _context.PlatformInquiries.AsNoTracking()
                .CountAsync(i => i.FromUserId == userId, ct);
            var openSent = await _context.PlatformInquiries.AsNoTracking()
                .CountAsync(i => i.FromUserId == userId && i.Status == "Open", ct);
            // Inbox: ToUserIds is a CSV of recipient ids.
            var inbox = await _context.PlatformInquiries.AsNoTracking()
                .Where(i => i.ToUserIds.Contains(userId))
                .Select(i => new { i.InquiryId, i.Status, i.ToUserIds })
                .ToListAsync(ct);
            var inboxCount = inbox.Count(i =>
                i.ToUserIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Any(id => string.Equals(id, userId, StringComparison.OrdinalIgnoreCase)));
            var openInbox = inbox.Count(i =>
                i.Status == "Open"
                && i.ToUserIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Any(id => string.Equals(id, userId, StringComparison.OrdinalIgnoreCase)));

            var text =
                $"Your inquiries: sent {sent} (open {openSent}). Inquiry inbox matching you: {inboxCount} (open {openInbox}).";
            result.DirectReply = text;
            result.Facts.Add(new YutaRetrievedFact
            {
                Kind = YutaFactKinds.Stat,
                Text = text,
                SourceType = "Inquiry",
                Title = "Inquiries"
            });
        }

        private async Task FillRecommendProductsAsync(
            YutaQueryResult result,
            string? niche,
            decimal? budget,
            CancellationToken ct)
        {
            var q = _context.MarketplaceItems.AsNoTracking()
                .Where(i =>
                    i.IsActive
                    && i.Status == ProductStatuses.Published
                    && i.AdminHiddenAt == null);

            if (budget.HasValue)
            {
                q = q.Where(i => (i.SalePrice ?? i.Price) <= budget.Value);
            }

            var tokens = YutaText.Tokenize(niche, 8);
            var scored = new List<(int Id, string Name, decimal Price, string Currency, bool Best)>();

            if (tokens.Count == 0)
            {
                var top = await q
                    .OrderByDescending(i => i.IsBestSeller)
                    .ThenByDescending(i => i.UpdatedAt)
                    .Take(YutaPolicy.MaxRecommend)
                    .Select(i => new { i.Id, i.Name, Price = i.SalePrice ?? i.Price, i.Currency, i.IsBestSeller })
                    .ToListAsync(ct);
                scored.AddRange(top.Select(i => (i.Id, i.Name, i.Price, i.Currency ?? "PKR", i.IsBestSeller)));
            }
            else
            {
                var candidates = await q
                    .OrderByDescending(i => i.IsBestSeller)
                    .ThenBy(i => i.SalePrice ?? i.Price)
                    .Take(120)
                    .Select(i => new
                    {
                        i.Id,
                        i.Name,
                        i.Description,
                        i.Tags,
                        i.SearchKeywords,
                        Price = i.SalePrice ?? i.Price,
                        i.Currency,
                        i.IsBestSeller
                    })
                    .ToListAsync(ct);

                scored.AddRange(candidates
                    .Select(i =>
                    {
                        var hay = $"{i.Name} {i.Description} {i.Tags} {i.SearchKeywords}".ToLowerInvariant();
                        var score = tokens.Count(t => hay.Contains(t, StringComparison.Ordinal));
                        if (i.IsBestSeller) score += 1;
                        return new
                        {
                            i.Id,
                            i.Name,
                            i.Price,
                            Currency = i.Currency ?? "PKR",
                            Best = i.IsBestSeller,
                            Score = score
                        };
                    })
                    .Where(x => x.Score > 0)
                    .OrderByDescending(x => x.Score)
                    .ThenBy(x => x.Price)
                    .Take(YutaPolicy.MaxRecommend)
                    .Select(x => (x.Id, x.Name, x.Price, x.Currency, x.Best)));
            }

            if (scored.Count == 0)
            {
                result.DirectReply = budget.HasValue
                    ? $"No published products matched{(string.IsNullOrWhiteSpace(niche) ? "" : $" \"{niche}\"")} within {budget.Value:0} PKR."
                    : (string.IsNullOrWhiteSpace(niche)
                        ? YutaPolicy.NoMatches
                        : $"No published products matched \"{niche}\".");
                return;
            }

            var header = budget.HasValue
                ? $"Top marketplace products (budget ≤ {budget.Value:0} PKR):"
                : "Top marketplace products from the database:";
            var lines = new List<string> { header };
            var n = 1;
            foreach (var p in scored)
            {
                var row = $"{n}. {p.Name} — {p.Price:0.##} {p.Currency ?? "PKR"}{(p.Best ? " (best seller)" : "")}";
                lines.Add(row);
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Match,
                    Text = row,
                    RecordId = p.Id.ToString(),
                    SourceType = "Product",
                    Title = p.Name
                });
                n++;
            }

            result.DirectReply = string.Join("\n", lines);
        }

        private async Task FillOrdersAsync(YutaQueryResult result, string userId, string role, CancellationToken ct)
        {
            var normalized = RoleNormalizer.Normalize(role);
            IQueryable<Entities.PlatformOrder> q = _context.PlatformOrders.AsNoTracking();

            if (string.Equals(normalized, AppRoles.Entrepreneur, StringComparison.OrdinalIgnoreCase))
            {
                q = q.Where(o => o.BuyerUserId == userId);
            }
            else if (string.Equals(normalized, AppRoles.Vendor, StringComparison.OrdinalIgnoreCase)
                     || string.Equals(normalized, AppRoles.Mentor, StringComparison.OrdinalIgnoreCase)
                     || string.Equals(normalized, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)
                     || string.Equals(normalized, AppRoles.Courier, StringComparison.OrdinalIgnoreCase))
            {
                q = q.Where(o => o.ProviderUserId == userId || o.CourierUserId == userId);
            }
            else if (string.Equals(normalized, AppRoles.Admin, StringComparison.OrdinalIgnoreCase))
            {
                // Admin asking "my orders" still scopes to their own buyer/provider rows.
                q = q.Where(o => o.BuyerUserId == userId || o.ProviderUserId == userId);
            }
            else
            {
                q = q.Where(o => o.BuyerUserId == userId || o.ProviderUserId == userId);
            }

            var total = await q.CountAsync(ct);
            var cancelled = await q.CountAsync(o => o.IsCancelled == true, ct);
            var pendingPayment = await q.CountAsync(
                o => o.IsCancelled != true && PendingPayments.Contains(o.PaymentStatus ?? ""), ct);
            var active = await q.CountAsync(
                o => o.IsCancelled != true
                     && !DeliveredFulfillment.Contains(o.FulfillmentStatus ?? "")
                     && !ClosedOrderStatuses.Contains(o.Status ?? ""), ct);

            var paymentLead = pendingPayment == 0
                ? "No — you have no pending payments/verification."
                : $"Yes — you have {pendingPayment} pending payment(s)/verification.";
            var deliveryLead = active == 0
                ? "Orders yet to be delivered: 0."
                : $"Orders yet to be delivered: {active}.";
            var cancelledLead = cancelled == 0
                ? "No — you have no cancelled orders."
                : $"Yes — you have {cancelled} cancelled order(s).";
            var text =
                $"{cancelledLead} {paymentLead} {deliveryLead} Total orders {total}.";

            result.DirectReply = text;
            result.Facts.Add(new YutaRetrievedFact
            {
                Kind = YutaFactKinds.Stat,
                Text = text,
                SourceType = "Order",
                Title = "My orders"
            });
        }

        private async Task FillSessionsAsync(YutaQueryResult result, string userId, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var q = _context.MentorBookings.AsNoTracking()
                .Where(b => b.EntrepreneurUserId == userId || b.MentorUserId == userId);

            var upcoming = await q
                .Where(b => ActiveBookingStatuses.Contains(b.Status)
                            && b.ScheduledAt >= now
                            && (b.ReservationExpiresAt == null || b.ReservationExpiresAt > now))
                .OrderBy(b => b.ScheduledAt)
                .Take(5)
                .ToListAsync(ct);

            var activeCount = upcoming.Count;
            if (activeCount == 0)
            {
                var text = "You have no active or upcoming mentor sessions in the database.";
                result.DirectReply = text;
                result.Facts.Add(new YutaRetrievedFact { Kind = YutaFactKinds.Stat, Text = text, Title = "My sessions" });
                return;
            }

            var lines = new List<string> { $"You have {activeCount} active/upcoming mentor session(s):" };
            foreach (var b in upcoming)
            {
                var counterpartId = b.EntrepreneurUserId == userId ? b.MentorUserId : b.EntrepreneurUserId;
                var name = await DisplayNameAsync(counterpartId, ct);
                var line = $"{name} — {b.ScheduledAt:u} UTC — status {b.Status}";
                lines.Add("- " + line);
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Stat,
                    Text = line,
                    RecordId = b.Id.ToString(),
                    SourceType = "Booking",
                    Title = name
                });
            }

            result.DirectReply = string.Join("\n", lines);
        }

        private async Task FillRecommendAsync(
            YutaQueryResult result,
            string role,
            string? niche,
            decimal? budget,
            bool listNames,
            bool listPrices,
            bool listDetails,
            CancellationToken ct)
        {
            var roleUsers = await (
                from p in _context.SetupPlatformMaster.AsNoTracking()
                join u in _context.Users.AsNoTracking() on p.UserId equals u.Id
                where p.RoleName == role && u.IsActive
                select new { u.Id, u.FirstName, u.MiddleName, u.LastName, u.UserName, u.IsVerified, u.Address, u.Address2 }
            ).ToListAsync(ct);

            if (roleUsers.Count == 0)
            {
                result.DirectReply = YutaPolicy.NoMatches;
                return;
            }

            var ids = roleUsers.Select(r => r.Id).ToList();
            var profiles = await _context.UserProfiles.AsNoTracking()
                .Where(p => ids.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, ct);

            var offerings = await _context.ServiceOfferings.AsNoTracking()
                .Where(o => ids.Contains(o.UserId) && o.IsActive && !o.SavedAsDraft)
                .ToListAsync(ct);

            Dictionary<string, decimal?> masterPrice = new(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string?> masterExtra = new(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string?> masterDisplay = new(StringComparer.OrdinalIgnoreCase);

            if (role == AppRoles.Mentor)
            {
                var rows = await _context.SetupMentorMaster.AsNoTracking()
                    .Where(m => ids.Contains(m.UserId))
                    .Select(m => new
                    {
                        m.UserId,
                        m.HourlyRate,
                        m.PrimaryCategory,
                        m.PrimaryDomain,
                        m.About,
                        m.DisplayName,
                        m.City,
                        m.SearchKeywords,
                        m.ExpertiseAreas,
                        m.IndustriesServed
                    })
                    .ToListAsync(ct);
                foreach (var r in rows)
                {
                    masterPrice[r.UserId] = r.HourlyRate;
                    masterExtra[r.UserId] =
                        $"{r.DisplayName}|{r.PrimaryCategory}|{r.PrimaryDomain}|{r.About}|{r.City}|{r.SearchKeywords}|{r.ExpertiseAreas}|{r.IndustriesServed}";
                    masterDisplay[r.UserId] = r.DisplayName;
                }
            }
            else if (role == AppRoles.Vendor)
            {
                var rows = await _context.SetupVendorMaster.AsNoTracking()
                    .Where(m => ids.Contains(m.UserId))
                    .Select(m => new
                    {
                        m.UserId,
                        m.MinOrderValue,
                        m.PrimaryCategory,
                        m.PrimaryDomain,
                        m.About,
                        m.BusinessName,
                        m.City,
                        m.SearchKeywords,
                        m.ProductTypes,
                        m.DeliveryAreas,
                        m.BusinessAddress
                    })
                    .ToListAsync(ct);
                foreach (var r in rows)
                {
                    masterPrice[r.UserId] = r.MinOrderValue;
                    masterExtra[r.UserId] =
                        $"{r.BusinessName}|{r.PrimaryCategory}|{r.PrimaryDomain}|{r.About}|{r.City}|{r.SearchKeywords}|{r.ProductTypes}|{r.DeliveryAreas}|{r.BusinessAddress}";
                    masterDisplay[r.UserId] = r.BusinessName;
                }
            }
            else if (role == AppRoles.Marketing)
            {
                var rows = await _context.SetupMarketingMaster.AsNoTracking()
                    .Where(m => ids.Contains(m.UserId))
                    .Select(m => new
                    {
                        m.UserId,
                        m.StartingPrice,
                        m.PrimaryCategory,
                        m.PrimaryDomain,
                        m.About,
                        m.AgencyName,
                        m.City,
                        m.SearchKeywords,
                        m.TargetIndustries
                    })
                    .ToListAsync(ct);
                foreach (var r in rows)
                {
                    masterPrice[r.UserId] = r.StartingPrice;
                    masterExtra[r.UserId] =
                        $"{r.AgencyName}|{r.PrimaryCategory}|{r.PrimaryDomain}|{r.About}|{r.City}|{r.SearchKeywords}|{r.TargetIndustries}";
                    masterDisplay[r.UserId] = r.AgencyName;
                }
            }
            else if (role == AppRoles.Courier)
            {
                var rows = await _context.SetupCouriorMaster.AsNoTracking()
                    .Where(m => ids.Contains(m.UserId))
                    .Select(m => new
                    {
                        m.UserId,
                        m.BaseDeliveryFee,
                        m.CoverageCities,
                        m.CoverageAreas,
                        m.PrimaryCategory,
                        m.PrimaryDomain,
                        m.About,
                        m.BusinessName,
                        m.City,
                        m.SearchKeywords
                    })
                    .ToListAsync(ct);
                foreach (var r in rows)
                {
                    masterPrice[r.UserId] = r.BaseDeliveryFee;
                    masterExtra[r.UserId] =
                        $"{r.BusinessName}|{r.PrimaryCategory}|{r.PrimaryDomain}|{r.CoverageCities}|{r.CoverageAreas}|{r.About}|{r.City}|{r.SearchKeywords}";
                    masterDisplay[r.UserId] = r.BusinessName;
                }
            }

            var nicheTokens = YutaText.Tokenize(niche, 8);
            var scored = new List<(
                string Id,
                string Name,
                string NicheLabel,
                decimal? Price,
                int Score,
                string Bio,
                string? ImageUrl,
                int PackageCount,
                string? PackagesSummary)>();

            foreach (var u in roleUsers)
            {
                profiles.TryGetValue(u.Id, out var profile);
                masterExtra.TryGetValue(u.Id, out var extra);
                var hay = string.Join(' ',
                    u.FirstName, u.MiddleName, u.LastName, u.UserName, u.Address, u.Address2,
                    profile?.Category, profile?.Domain, profile?.Bio,
                    extra);

                var userOfferings = offerings
                    .Where(o => o.UserId == u.Id)
                    .OrderBy(o => o.BasePrice)
                    .ToList();
                var offeringMin = userOfferings.Count == 0 ? (decimal?)null : userOfferings.Min(o => o.BasePrice);
                masterPrice.TryGetValue(u.Id, out var mPrice);
                var price = offeringMin ?? mPrice;

                var score = 0;
                if (nicheTokens.Count == 0)
                {
                    score = u.IsVerified ? 2 : 1;
                }
                else
                {
                    foreach (var t in nicheTokens)
                    {
                        if (hay.Contains(t, StringComparison.OrdinalIgnoreCase))
                        {
                            score += 3;
                        }
                    }

                    foreach (var o in userOfferings)
                    {
                        var oh = $"{o.Title} {o.Category} {o.Domain} {o.Description}";
                        foreach (var t in nicheTokens)
                        {
                            if (oh.Contains(t, StringComparison.OrdinalIgnoreCase))
                            {
                                score += 2;
                            }
                        }
                    }
                }

                var requireNicheHit = nicheTokens.Count > 0
                    && role != AppRoles.Marketing
                    && role != AppRoles.Courier;
                if (requireNicheHit && score == 0)
                {
                    continue;
                }

                if (u.IsVerified)
                {
                    score += 1;
                }

                if (profile?.IsProfileComplete == true)
                {
                    score += 1;
                }

                masterDisplay.TryGetValue(u.Id, out var displayOverride);
                var name = !string.IsNullOrWhiteSpace(displayOverride)
                    ? displayOverride!.Trim()
                    : $"{u.FirstName} {u.LastName}".Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = u.UserName ?? u.Id;
                }

                var nicheLabel = string.Join(
                    " / ",
                    new[] { profile?.Category, profile?.Domain }
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                if (string.IsNullOrWhiteSpace(nicheLabel) && !string.IsNullOrWhiteSpace(extra))
                {
                    var parts = extra!.Split('|');
                    nicheLabel = string.Join(
                        " / ",
                        parts.Skip(1).Take(2).Where(s => !string.IsNullOrWhiteSpace(s)));
                }

                var bioSource = profile?.Bio;
                if (string.IsNullOrWhiteSpace(bioSource) && !string.IsNullOrWhiteSpace(extra))
                {
                    var parts = extra!.Split('|');
                    bioSource = parts.Length > 3 ? parts[^1] : null;
                }

                var bio = YutaText.Sanitize(bioSource, 140) ?? string.Empty;
                string? packagesSummary = null;
                if (userOfferings.Count > 0)
                {
                    var first = userOfferings[0];
                    packagesSummary = userOfferings.Count == 1
                        ? $"{first.Title} from {first.BasePrice:0} PKR"
                        : $"{first.Title} from {first.BasePrice:0} PKR · {userOfferings.Count - 1} more";
                }

                scored.Add((
                    u.Id,
                    name,
                    nicheLabel,
                    price,
                    score,
                    bio,
                    profile?.ProfileImageUrl,
                    userOfferings.Count,
                    packagesSummary));
            }

            var nicheHits = scored.Where(s => s.Score >= 3).ToList();
            var pool = nicheHits.Count > 0 ? nicheHits : scored;

            List<(string Id, string Name, string NicheLabel, decimal? Price, int Score, string Bio, string? ImageUrl, int PackageCount, string? PackagesSummary)> top;
            var usedNearOver = false;

            if (budget.HasValue)
            {
                var under = pool
                    .Where(s => s.Price.HasValue && s.Price.Value <= budget.Value)
                    .OrderByDescending(s => s.Score)
                    .ThenBy(s => budget.Value - s.Price!.Value)
                    .ToList();

                var over = pool
                    .Where(s => s.Price.HasValue && s.Price.Value > budget.Value)
                    .OrderByDescending(s => s.Score)
                    .ThenBy(s => s.Price!.Value - budget.Value)
                    .ToList();

                var unknown = pool
                    .Where(s => !s.Price.HasValue)
                    .OrderByDescending(s => s.Score)
                    .ToList();

                top = under.Take(YutaPolicy.MaxRecommend).ToList();
                if (top.Count < YutaPolicy.MaxRecommend)
                {
                    var need = YutaPolicy.MaxRecommend - top.Count;
                    var nearOver = over.Take(need).ToList();
                    if (nearOver.Count > 0)
                    {
                        usedNearOver = under.Count == 0;
                        top.AddRange(nearOver);
                    }
                }

                if (top.Count < YutaPolicy.MaxRecommend && role != AppRoles.Marketing && role != AppRoles.Courier)
                {
                    var need = YutaPolicy.MaxRecommend - top.Count;
                    top.AddRange(unknown.Take(need));
                }
            }
            else
            {
                top = pool
                    .OrderByDescending(s => s.Score)
                    .ThenBy(s => s.Price ?? decimal.MaxValue)
                    .Take(YutaPolicy.MaxRecommend)
                    .ToList();
            }

            if (top.Count == 0)
            {
                result.DirectReply = YutaPolicy.NoMatches;
                return;
            }

            var nicheBit = string.IsNullOrWhiteSpace(niche) ? role.ToLowerInvariant() : niche;
            if (listNames || listPrices || listDetails)
            {
                string BuildList(int count)
                {
                    var slice = top.Take(count).Select(row =>
                        DescribeFollowUp(row.Name, row.NicheLabel, row.Price, listPrices, listDetails));
                    var lines = new List<string> { $"{ProviderLabel(role)}:" };
                    lines.AddRange(slice.Select(line => $"- {line}"));
                    var extra = roleUsers.Count - count;
                    if (extra > 0)
                    {
                        lines.Add($"- and {extra} more");
                    }

                    return string.Join("\n", lines);
                }

                var reply = BuildList(top.Count);
                for (var count = top.Count; count >= 1; count--)
                {
                    var candidate = BuildList(count);
                    reply = candidate;
                    if (candidate.Length <= YutaPolicy.MaxListReplyChars)
                    {
                        break;
                    }
                }

                result.DirectReply = reply.Length <= YutaPolicy.MaxListReplyChars
                    ? reply
                    : reply[..(YutaPolicy.MaxListReplyChars - 1)].TrimEnd() + "…";
            }
            else if (budget.HasValue && usedNearOver)
            {
                result.DirectReply = $"Nothing under {budget.Value:0} PKR — closest priced {role.ToLowerInvariant()}s:";
            }
            else if (budget.HasValue)
            {
                result.DirectReply = $"Closest {role.ToLowerInvariant()}s for {nicheBit} within {budget.Value:0} PKR.";
            }
            else
            {
                result.DirectReply = $"Here are {role.ToLowerInvariant()}s for {nicheBit}.";
            }

            foreach (var row in top)
            {
                var pricePart = row.Price.HasValue ? $" from {row.Price.Value:0} PKR" : "";
                result.Facts.Add(new YutaRetrievedFact
                {
                    Kind = YutaFactKinds.Match,
                    Text = $"{row.Name}{pricePart}",
                    RecordId = row.Id,
                    Role = role,
                    SourceType = YutaSourceTypes.Profile,
                    Title = row.Name,
                    DisplayName = row.Name,
                    Niche = string.IsNullOrWhiteSpace(row.NicheLabel) ? niche : row.NicheLabel,
                    Bio = row.Bio,
                    ProfileImageUrl = row.ImageUrl,
                    StartingPrice = row.Price,
                    Currency = row.Price.HasValue ? "PKR" : null,
                    PackageCount = row.PackageCount,
                    PackagesSummary = row.PackagesSummary
                });
            }
        }

        private async Task<string> DisplayNameAsync(string userId, CancellationToken ct)
        {
            var u = await _context.Users.AsNoTracking()
                .Where(x => x.Id == userId)
                .Select(x => new { x.FirstName, x.LastName, x.UserName })
                .FirstOrDefaultAsync(ct);
            if (u == null)
            {
                return "User";
            }

            var name = $"{u.FirstName} {u.LastName}".Trim();
            return string.IsNullOrWhiteSpace(name) ? (u.UserName ?? "User") : name;
        }

        private static string NavigationReply(string role, string? niche)
        {
            if (string.Equals(niche, "services", StringComparison.OrdinalIgnoreCase))
            {
                return "Open Marketplace → Discover Services, or Compare Services for up to 3 packages.";
            }

            if (!string.IsNullOrWhiteSpace(niche))
            {
                var screen = niche.Trim().ToLowerInvariant();
                return screen switch
                {
                    "messages" or "inbox" => "Open Messages from the top bar or sidebar inbox.",
                    "notifications" => "Open Notifications from the bell icon in the top bar.",
                    "orders" => "Open Orders from the sidebar.",
                    "cart" or "checkout" => "Open Cart from the sidebar, then Checkout when ready.",
                    "marketplace" => "Open Marketplace from the sidebar to browse products.",
                    "discover" => "Open Discover from the sidebar to find providers.",
                    "profile" or "settings" => "Open Profile / Account Settings from the sidebar.",
                    "pricing" => "Open Gig Profile → Service Pricing from the sidebar.",
                    "inventory" or "products" => "Open Product Management → Inventory / My Products from the sidebar.",
                    "connections" => "Open Network → My Connections from the sidebar.",
                    "favorites" => "Open Favorites from the sidebar.",
                    "sessions" => "Open My Sessions / Sessions Bookings from the sidebar.",
                    "verification" => "Open Verification from the admin sidebar.",
                    "reports" => "Open Reports from the admin sidebar.",
                    _ => NavigationForRole(role)
                };
            }

            return NavigationForRole(role);
        }

        private static string NavigationForRole(string role) => RoleNormalizer.Normalize(role) switch
        {
            AppRoles.Admin =>
                "Sidebar: Users, Verification, Product Approvals, Marketplace, Reports, Messages.",
            AppRoles.Entrepreneur =>
                "Sidebar: Marketplace, Discover, Book 1-on-1, Network, Cart, Orders, Messages.",
            AppRoles.Mentor =>
                "Sidebar: My Sessions, Gig Profile, Service Pricing, Marketplace, Network, Messages.",
            AppRoles.Vendor =>
                "Sidebar: Product Management, Marketplace, Gig Profile, Messages.",
            AppRoles.Marketing =>
                "Sidebar: Gig Profile, Service Pricing, Marketplace Discover/Compare, Messages.",
            AppRoles.Courier =>
                "Sidebar: Gig Profile, Orders, Marketplace Discover/Compare, Network, Messages.",
            _ => "Use the sidebar for Marketplace, Discover, Network, Orders, or Messages."
        };
    }
}
