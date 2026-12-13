using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;

namespace Upstart.Services.Platform
{
    public interface IInvoicePdfService
    {
        Task<string> GenerateAndStoreAsync(PlatformOrder order, string webRootPath);
    }

    public class InvoicePdfService : IInvoicePdfService
    {
        private static readonly string BrandNavy = "#16255a";
        private static readonly string BrandBlue = "#1d5cff";
        private static readonly string BrandInk = "#101828";
        private static readonly string BrandMuted = "#667085";
        private static readonly string BrandSoft = "#eef4ff";
        private static readonly string BrandLine = "#e4e9f2";

        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        static InvoicePdfService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public InvoicePdfService(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<string> GenerateAndStoreAsync(PlatformOrder order, string webRootPath)
        {
            var invoiceNumber = string.IsNullOrWhiteSpace(order.InvoiceNumber)
                ? $"INV-{order.OrderNumber}"
                : order.InvoiceNumber!;

            var relativeDir = Path.Combine("uploads", "invoices");
            var absoluteDir = Path.Combine(webRootPath, relativeDir);
            Directory.CreateDirectory(absoluteDir);

            var safeFile = SanitizeFileName(invoiceNumber);
            var absolutePdf = Path.Combine(absoluteDir, $"{safeFile}.pdf");
            var absoluteHtml = Path.Combine(absoluteDir, $"{safeFile}.html");
            var relativeUrl = $"/{relativeDir.Replace('\\', '/')}/{safeFile}.pdf";

            if (order.LineItems == null || order.LineItems.Count == 0)
            {
                await _context.Entry(order).Collection(o => o.LineItems).LoadAsync();
            }

            var lineItems = order.LineItems?.ToList() ?? new List<OrderLineItem>();
            var buyerName = await ResolveDisplayNameAsync(order.BuyerUserId);
            var providerName = await ResolveDisplayNameAsync(order.ProviderUserId);
            var buyerRole = await ResolveRoleAsync(order.BuyerUserId) ?? "Customer";
            var providerRole = string.IsNullOrWhiteSpace(order.ProviderRole)
                ? (await ResolveRoleAsync(order.ProviderUserId) ?? "Provider")
                : order.ProviderRole.Trim();

            var paymentMethod = FormatPaymentMethod(order.PaymentMethod);
            var paymentStatus = string.IsNullOrWhiteSpace(order.PaymentStatus)
                ? "Pending"
                : order.PaymentStatus.Trim();
            var chipClass = PaymentStatusChip(paymentStatus);
            var issuedAt = FormatIssuedAt(order.CreatedDate);
            var money = (decimal amount) => $"PKR {amount.ToString("N2", CultureInfo.InvariantCulture)}";
            var grandPlain = order.TotalAmount.ToString("N2", CultureInfo.InvariantCulture);
            var taxAmount = order.TaxAmount ?? 0m;
            var platformFee = order.PlatformFeeAmount ?? 0m;
            var subtotalAmount = order.SubtotalAmount
                ?? MarketplaceTax.RoundMoney(order.TotalAmount - taxAmount - platformFee);
            var taxRate = order.TaxRate ?? 0m;
            var taxRateLabel = taxRate > 0
                ? $"{(taxRate * 100m).ToString("0.##", CultureInfo.InvariantCulture)}%"
                : "0%";

            var html = await RenderHtmlTemplateAsync(
                invoiceNumber,
                order.OrderNumber,
                issuedAt,
                paymentMethod,
                paymentStatus,
                chipClass,
                buyerName,
                buyerRole,
                providerName,
                providerRole,
                lineItems,
                order,
                money,
                grandPlain,
                subtotalAmount,
                taxAmount,
                taxRateLabel,
                platformFee);

            await File.WriteAllTextAsync(absoluteHtml, html, Encoding.UTF8);

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(0);
                    page.DefaultTextStyle(x => x.FontColor(BrandInk).FontSize(10));

                    page.Content().Column(root =>
                    {
                        root.Item().Background(BrandNavy).PaddingHorizontal(36).PaddingVertical(22).Row(row =>
                        {
                            row.RelativeItem().Column(col =>
                            {
                                col.Item().Text("UPSTART").FontColor(Colors.White).Bold().FontSize(22);
                                col.Item().PaddingTop(4).Text("The centralized ecosystem for e-commerce growth")
                                    .FontColor("#a9b8e8").FontSize(9);
                            });
                            row.ConstantItem(190).AlignRight().Column(col =>
                            {
                                col.Item().AlignRight().Text("INVOICE").FontColor(Colors.White).SemiBold().FontSize(16);
                                col.Item().AlignRight().PaddingTop(4).Text(invoiceNumber)
                                    .FontColor("#c4d0f5").FontSize(9);
                            });
                        });

                        root.Item().Height(4).Background(BrandBlue);

                        root.Item().PaddingHorizontal(36).PaddingTop(20).PaddingBottom(16).Column(body =>
                        {
                            body.Item().Border(1).BorderColor(BrandLine).Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    c.RelativeColumn(3);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(2);
                                });
                                table.Header(h =>
                                {
                                    h.Cell().Background(BrandNavy).Padding(8).Text("Order ID").FontColor(Colors.White).SemiBold().FontSize(9);
                                    h.Cell().Background(BrandNavy).Padding(8).Text("Issued on").FontColor(Colors.White).SemiBold().FontSize(9);
                                    h.Cell().Background(BrandNavy).Padding(8).Text("Payment method").FontColor(Colors.White).SemiBold().FontSize(9);
                                    h.Cell().Background(BrandNavy).Padding(8).Text("Payment status").FontColor(Colors.White).SemiBold().FontSize(9);
                                });
                                table.Cell().Border(1).BorderColor(BrandLine).Padding(8).Text(order.OrderNumber).Bold().FontSize(10);
                                table.Cell().Border(1).BorderColor(BrandLine).Padding(8).Text(issuedAt).Bold().FontSize(10);
                                table.Cell().Border(1).BorderColor(BrandLine).Padding(8).Text(paymentMethod).Bold().FontSize(10);
                                table.Cell().Border(1).BorderColor(BrandLine).Padding(8).Text(paymentStatus).Bold().FontSize(10);
                            });

                            body.Item().PaddingTop(16).Row(parties =>
                            {
                                parties.RelativeItem().Background(BrandSoft).Padding(12).Column(c =>
                                {
                                    c.Item().Text("Billed to").FontColor(BrandBlue).SemiBold().FontSize(9);
                                    c.Item().PaddingTop(4).Text(buyerName).Bold().FontSize(12);
                                    c.Item().PaddingTop(2).Text(buyerRole).FontColor(BrandMuted).FontSize(9);
                                });
                                parties.ConstantItem(12);
                                parties.RelativeItem().Border(1).BorderColor(BrandLine).Padding(12).Column(c =>
                                {
                                    c.Item().Text("Provided by").FontColor(BrandBlue).SemiBold().FontSize(9);
                                    c.Item().PaddingTop(4).Text(providerName).Bold().FontSize(12);
                                    c.Item().PaddingTop(2).Text(providerRole).FontColor(BrandMuted).FontSize(9);
                                });
                            });

                            body.Item().PaddingTop(16).Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    c.RelativeColumn(4);
                                    c.ConstantColumn(36);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(2);
                                });
                                table.Header(h =>
                                {
                                    h.Cell().Background(BrandNavy).Padding(6).Text("Product").FontColor(Colors.White).SemiBold().FontSize(8);
                                    h.Cell().Background(BrandNavy).Padding(6).AlignRight().Text("Qty").FontColor(Colors.White).SemiBold().FontSize(8);
                                    h.Cell().Background(BrandNavy).Padding(6).AlignRight().Text("Unit").FontColor(Colors.White).SemiBold().FontSize(8);
                                    h.Cell().Background(BrandNavy).Padding(6).AlignRight().Text("Subtotal").FontColor(Colors.White).SemiBold().FontSize(8);
                                    h.Cell().Background(BrandNavy).Padding(6).AlignRight().Text($"Tax ({taxRateLabel})").FontColor(Colors.White).SemiBold().FontSize(8);
                                    h.Cell().Background(BrandNavy).Padding(6).AlignRight().Text("Total").FontColor(Colors.White).SemiBold().FontSize(8);
                                });

                                if (lineItems.Count == 0)
                                {
                                    var lineSub = subtotalAmount;
                                    var lineTax = taxAmount;
                                    var linePay = order.TotalAmount;
                                    table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).Column(c =>
                                    {
                                        c.Item().Text(order.ListingTitle).Bold().FontSize(10);
                                        if (!string.IsNullOrWhiteSpace(order.ListingDescription))
                                            c.Item().PaddingTop(2).Text(Truncate(order.ListingDescription!, 140))
                                                .FontColor(BrandMuted).FontSize(8);
                                    });
                                    table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(order.Quantity.ToString()).FontSize(9);
                                    table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(money(order.PriceSnapshot)).FontSize(9);
                                    table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(money(lineSub)).FontSize(9);
                                    table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(money(lineTax)).FontSize(9);
                                    table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(money(linePay)).Bold().FontSize(9);
                                }
                                else
                                {
                                    foreach (var line in lineItems)
                                    {
                                        var lineTax = line.TaxAmount ?? 0m;
                                        var linePay = MarketplaceTax.RoundMoney(line.LineTotal + lineTax);
                                        table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).Text(line.ProductName).Bold().FontSize(10);
                                        table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(line.Quantity.ToString()).FontSize(9);
                                        table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(money(line.UnitPrice)).FontSize(9);
                                        table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(money(line.LineTotal)).FontSize(9);
                                        table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(money(lineTax)).FontSize(9);
                                        table.Cell().BorderBottom(1).BorderColor(BrandLine).Padding(8).AlignRight().Text(money(linePay)).Bold().FontSize(9);
                                    }
                                }
                            });

                            body.Item().PaddingTop(14).AlignRight().Width(240).Column(tot =>
                            {
                                tot.Item().Row(r =>
                                {
                                    r.RelativeItem().Text("Subtotal").FontColor(BrandMuted);
                                    r.ConstantItem(110).AlignRight().Text(money(subtotalAmount)).SemiBold();
                                });
                                tot.Item().PaddingTop(4).Row(r =>
                                {
                                    r.RelativeItem().Text($"Tax rate").FontColor(BrandMuted);
                                    r.ConstantItem(110).AlignRight().Text(taxRateLabel).SemiBold();
                                });
                                tot.Item().PaddingTop(4).Row(r =>
                                {
                                    r.RelativeItem().Text("Total tax").FontColor(BrandMuted);
                                    r.ConstantItem(110).AlignRight().Text(money(taxAmount)).SemiBold();
                                });
                                tot.Item().PaddingTop(4).Row(r =>
                                {
                                    r.RelativeItem().Text("Platform fee").FontColor(BrandMuted);
                                    r.ConstantItem(110).AlignRight().Text(money(platformFee)).SemiBold();
                                });
                                tot.Item().PaddingTop(8).Background(BrandNavy).Padding(12).Row(r =>
                                {
                                    r.RelativeItem().Text("Final invoice total").FontColor("#c4d0f5").SemiBold();
                                    r.ConstantItem(120).AlignRight().Text($"{grandPlain} PKR")
                                        .FontColor(Colors.White).Bold().FontSize(13);
                                });
                            });

                            if (IsPendingPayment(paymentStatus))
                            {
                                body.Item().PaddingTop(16).Background(BrandSoft).Border(1).BorderColor("#d3e2ff")
                                    .Padding(12)
                                    .Text("Payment pending. Your order is confirmed once payment is verified. Quote your Order ID when contacting support.")
                                    .FontColor("#27407d").FontSize(9);
                            }
                        });

                        root.Item().PaddingHorizontal(36).PaddingTop(20).PaddingBottom(24)
                            .BorderTop(1).BorderColor(BrandLine).PaddingTop(12)
                            .Row(foot =>
                            {
                                foot.RelativeItem().Text("Generated by Upstart · Keep your Order ID for support.")
                                    .FontColor(BrandMuted).FontSize(8);
                                foot.ConstantItem(140).AlignRight().Text(order.OrderNumber)
                                    .FontColor(BrandMuted).FontSize(8);
                            });
                    });
                });
            }).GeneratePdf(absolutePdf);

            order.InvoiceNumber = invoiceNumber;
            order.InvoiceUrl = relativeUrl;
            return relativeUrl;
        }

        private async Task<string> RenderHtmlTemplateAsync(
            string invoiceNumber,
            string orderNumber,
            string issuedAt,
            string paymentMethod,
            string paymentStatus,
            string chipClass,
            string buyerName,
            string buyerRole,
            string providerName,
            string providerRole,
            List<OrderLineItem> lineItems,
            PlatformOrder order,
            Func<decimal, string> money,
            string grandPlain,
            decimal subtotalAmount,
            decimal taxAmount,
            string taxRateLabel,
            decimal platformFee)
        {
            var templatePath = Path.Combine(_env.ContentRootPath, "Templates", "InvoiceTemplate.html");
            if (!File.Exists(templatePath))
            {
                // Fallback if content root differs (published layout).
                templatePath = Path.Combine(AppContext.BaseDirectory, "Templates", "InvoiceTemplate.html");
            }

            var template = File.Exists(templatePath)
                ? await File.ReadAllTextAsync(templatePath)
                : MinimalHtmlFallback();

            var lines = new StringBuilder();
            if (lineItems.Count == 0)
            {
                lines.Append(LineItemHtml(
                    order.ListingTitle,
                    order.ListingDescription,
                    order.Quantity,
                    money(order.PriceSnapshot),
                    money(subtotalAmount),
                    money(taxAmount),
                    money(order.TotalAmount)));
            }
            else
            {
                foreach (var line in lineItems)
                {
                    var lineTax = line.TaxAmount ?? 0m;
                    var linePay = MarketplaceTax.RoundMoney(line.LineTotal + lineTax);
                    lines.Append(LineItemHtml(
                        line.ProductName,
                        null,
                        line.Quantity,
                        money(line.UnitPrice),
                        money(line.LineTotal),
                        money(lineTax),
                        money(linePay)));
                }
            }

            return template
                .Replace("{{invoice_no}}", WebUtility.HtmlEncode(invoiceNumber), StringComparison.Ordinal)
                .Replace("{{order_id}}", WebUtility.HtmlEncode(orderNumber), StringComparison.Ordinal)
                .Replace("{{issued_at}}", WebUtility.HtmlEncode(issuedAt), StringComparison.Ordinal)
                .Replace("{{payment_method}}", WebUtility.HtmlEncode(paymentMethod), StringComparison.Ordinal)
                .Replace("{{payment_status}}", WebUtility.HtmlEncode(paymentStatus), StringComparison.Ordinal)
                .Replace("{{payment_status_chip}}", WebUtility.HtmlEncode(chipClass), StringComparison.Ordinal)
                .Replace("{{buyer_name}}", WebUtility.HtmlEncode(buyerName), StringComparison.Ordinal)
                .Replace("{{buyer_role}}", WebUtility.HtmlEncode(buyerRole), StringComparison.Ordinal)
                .Replace("{{provider_name}}", WebUtility.HtmlEncode(providerName), StringComparison.Ordinal)
                .Replace("{{provider_role}}", WebUtility.HtmlEncode(providerRole), StringComparison.Ordinal)
                .Replace("{{line_items}}", lines.ToString(), StringComparison.Ordinal)
                .Replace("{{subtotal}}", WebUtility.HtmlEncode(money(subtotalAmount)), StringComparison.Ordinal)
                .Replace("{{tax_rate_label}}", WebUtility.HtmlEncode(taxRateLabel), StringComparison.Ordinal)
                .Replace("{{tax_amount}}", WebUtility.HtmlEncode(money(taxAmount)), StringComparison.Ordinal)
                .Replace("{{platform_fee}}", WebUtility.HtmlEncode(money(platformFee)), StringComparison.Ordinal)
                .Replace("{{grand_total}}", WebUtility.HtmlEncode(grandPlain), StringComparison.Ordinal)
                .Replace("{{payment_note_class}}", IsPendingPayment(paymentStatus) ? "" : "hidden", StringComparison.Ordinal);
        }

        private static string LineItemHtml(
            string title,
            string? detail,
            int qty,
            string unit,
            string subtotal,
            string tax,
            string total) =>
            $@"
        <tr class=""item"">
          <td>
            <div class=""title"">{WebUtility.HtmlEncode(title)}</div>
            {(string.IsNullOrWhiteSpace(detail) ? "" : $@"<div class=""sub"">{WebUtility.HtmlEncode(Truncate(detail!, 220))}</div>")}
          </td>
          <td class=""num"">{qty}</td>
          <td class=""num"">{WebUtility.HtmlEncode(unit)}</td>
          <td class=""num"">{WebUtility.HtmlEncode(subtotal)}</td>
          <td class=""num"">{WebUtility.HtmlEncode(tax)}</td>
          <td class=""num""><b>{WebUtility.HtmlEncode(total)}</b></td>
        </tr>";

        private static string MinimalHtmlFallback() =>
            "<!DOCTYPE html><html><body><h1>{{invoice_no}}</h1><p>{{order_id}}</p><p>{{buyer_name}} / {{provider_name}}</p>{{line_items}}<p>{{grand_total}} PKR</p></body></html>";

        private async Task<string> ResolveDisplayNameAsync(string? userId)
        {
            var key = (userId ?? string.Empty).Trim();
            if (key.Length == 0)
                return "Customer";

            var user = await _context.Users.AsNoTracking()
                .Where(u => u.Id == key)
                .Select(u => new { u.FirstName, u.MiddleName, u.LastName, u.UserName })
                .FirstOrDefaultAsync();

            if (user == null)
                return "Customer";

            var full = string.Join(
                " ",
                new[] { user.FirstName, user.MiddleName, user.LastName }
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => p!.Trim()));

            if (full.Length > 0)
                return full;

            return string.IsNullOrWhiteSpace(user.UserName) ? "Customer" : user.UserName.Trim();
        }

        private async Task<string?> ResolveRoleAsync(string? userId)
        {
            var key = (userId ?? string.Empty).Trim();
            if (key.Length == 0)
                return null;

            var role = await _context.SetupPlatformMaster.AsNoTracking()
                .Where(p => p.UserId == key)
                .Select(p => p.RoleName)
                .FirstOrDefaultAsync();

            return string.IsNullOrWhiteSpace(role) ? null : RoleNormalizer.Normalize(role);
        }

        private static string FormatPaymentMethod(string? raw)
        {
            var n = PaymentMethods.Normalize(raw);
            return n switch
            {
                var x when PaymentMethods.IsStripe(x) => "Card",
                var x when PaymentMethods.IsCashOnDelivery(x) => "Cash on Delivery",
                _ => "IBFT"
            };
        }

        private static string PaymentStatusChip(string status)
        {
            var key = status.Trim().ToLowerInvariant().Replace("_", "").Replace(" ", "");
            if (key is "paid" or "verified" or "completed" or "confirmed" or "pendingcollection" or "cashondelivery")
                return "chip--paid";
            if (key is "failed" or "rejected" or "declined")
                return "chip--failed";
            if (key is "cancelled" or "canceled" or "refunded")
                return "chip--neutral";
            if (key is "pendingverification" or "checkoutstarted")
                return "chip--pending";
            return "chip--pending";
        }

        private static bool IsPendingPayment(string status)
        {
            var key = status.Trim().ToLowerInvariant().Replace("_", "").Replace(" ", "");
            return key is "pending" or "awaitingpayment" or "checkoutstarted" or "pendingverification";
        }

        /// <summary>Local calendar date/time — no UTC suffix on the invoice.</summary>
        private static string FormatIssuedAt(DateTime created)
        {
            var local = created.Kind == DateTimeKind.Utc
                ? created.ToLocalTime()
                : DateTime.SpecifyKind(created, DateTimeKind.Local);
            return local.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
        }

        private static string SanitizeFileName(string value)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(value.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray());
            return string.IsNullOrWhiteSpace(cleaned) ? "invoice" : cleaned;
        }

        private static string Truncate(string value, int max) =>
            value.Length <= max ? value : value[..max] + "…";
    }
}
