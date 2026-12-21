using System.Data;
using ClosedXML.Excel;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Auth;

namespace Upstart.Services.Platform
{
    public class ReportProcedureService : IReportProcedureService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IRoleService _roleService;

        public ReportProcedureService(
            AppDbContext context,
            IConfiguration configuration,
            IRoleService roleService)
        {
            _context = context;
            _configuration = configuration;
            _roleService = roleService;
        }

        /// <summary>FYP-visible report keys. Other catalog entries stay in code but are hidden.</summary>
        private static readonly HashSet<string> FypReportKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "pending-verification",
            "connection-requests",
            "incomplete-profiles",
            "vendor-sales",
            "monthly-orders",
            "stock-balance",
            "order-status",
            "payment-status",
            "mentor-sessions",
            "mentor-upcoming-sessions",
        };

        public async Task<List<ReportCatalogItemDto>> GetCatalogAsync(string userId)
        {
            var access = await ResolveAccessAsync(userId);
            return Catalog
                .Where(item => FypReportKeys.Contains(item.Key) && CanAccess(item, access))
                .Select(ToCatalogDto)
                .ToList();
        }

        public async Task<ReportResultDto> RunAsync(string userId, string reportKey, ReportQuery query)
        {
            var access = await ResolveAccessAsync(userId);
            var definition = FindDefinition(reportKey, access);
            query ??= new ReportQuery();
            NormalizeQuery(definition, query, access);

            var rows = await ExecuteAsync(definition, query, access);
            rows = ScopeRows(definition, rows, access);

            var columns = rows.Count > 0
                ? rows[0].Keys.ToList()
                : FallbackColumnsFor(definition, query);

            return new ReportResultDto
            {
                Key = definition.Key,
                Title = definition.Title,
                Count = rows.Count,
                Columns = columns,
                Rows = rows
            };
        }

        public async Task<byte[]> ExportExcelAsync(string userId, string reportKey, ReportQuery query)
        {
            var result = await RunAsync(userId, reportKey, query);
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add(SanitizeSheetName(result.Title));

            for (var i = 0; i < result.Columns.Count; i++)
                sheet.Cell(1, i + 1).Value = Humanize(result.Columns[i]);

            if (result.Columns.Count > 0)
                sheet.Row(1).Style.Font.Bold = true;

            for (var r = 0; r < result.Rows.Count; r++)
            {
                for (var c = 0; c < result.Columns.Count; c++)
                {
                    result.Rows[r].TryGetValue(result.Columns[c], out var value);
                    sheet.Cell(r + 2, c + 1).Value = FormatExcelValue(value);
                }
            }

            if (result.Columns.Count > 0)
                sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private async Task<List<Dictionary<string, object?>>> ExecuteAsync(
            ReportDefinition definition,
            ReportQuery query,
            AccessContext access)
        {
            var connectionString = _configuration.GetConnectionString("Upstart")
                ?? throw new InvalidOperationException("Database connection is not configured.");

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = definition.Procedure;
            command.CommandType = CommandType.StoredProcedure;
            command.CommandTimeout = 60;

            await BindParametersAsync(command, definition, query, access);

            var rows = new List<Dictionary<string, object?>>();
            await using var reader = await command.ExecuteReaderAsync();

            if (HasErrorShape(reader))
            {
                if (await reader.ReadAsync())
                {
                    var message = ReadString(reader, "ErrorMessage") ?? "The report procedure failed.";
                    throw new InvalidOperationException(message);
                }

                throw new InvalidOperationException("The report procedure failed.");
            }

            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    var name = reader.GetName(i);
                    row[name] = reader.IsDBNull(i) ? null : NormalizeValue(reader.GetValue(i));
                }
                rows.Add(row);
            }

            return rows;
        }

        private async Task BindParametersAsync(
            SqlCommand command,
            ReportDefinition definition,
            ReportQuery query,
            AccessContext access)
        {
            foreach (var parameter in definition.Parameters)
            {
                switch (parameter)
                {
                    case "ProviderUserId":
                    case "VendorUserId":
                    case "CourierUserId":
                    case "MarketingUserId":
                        AddNullable(command, "@" + parameter, await ResolveScopedUserIdAsync(definition, query, access));
                        break;
                    case "MentorUserName":
                        AddNullable(command, "@MentorUserName", await ResolveMentorUserNameAsync(query, access));
                        break;
                    case "VendorSearch":
                        AddNullable(command, "@VendorSearch", ResolveVendorSearch(query, access));
                        break;
                    case "RoleName":
                        AddNullable(command, "@RoleName", ResolveRoleName(definition, query, access));
                        break;
                    case "FromDate":
                        AddDate(command, "@FromDate", query.FromDate);
                        break;
                    case "ToDate":
                        AddDate(command, "@ToDate", query.ToDate);
                        break;
                    case "Year":
                        command.Parameters.Add(new SqlParameter("@Year", SqlDbType.Int)
                        {
                            Value = query.FromDate?.Year ?? DateTime.UtcNow.Year
                        });
                        break;
                    case "Month":
                        command.Parameters.Add(new SqlParameter("@Month", SqlDbType.Int)
                        {
                            Value = query.FromDate?.Month ?? DateTime.UtcNow.Month
                        });
                        break;
                    case "IsActive":
                        // Modified marketing/courier SPs declare @IsActive as TINYINT (0/1).
                        AddTinyInt(command, "@IsActive", query.IsActive);
                        break;
                    case "PaidOnly":
                        AddBit(command, "@PaidOnly", query.PaidOnly ?? true);
                        break;
                    case "ShowReviewDetails":
                        // Modified SP_REPORT_RATINGS declares @ShowReviewDetails as TINYINT (0/1).
                        AddTinyInt(command, "@ShowReviewDetails", query.ShowReviewDetails ?? false);
                        break;
                    case "SummaryOnly":
                        AddBit(command, "@SummaryOnly", query.SummaryOnly ?? false);
                        break;
                    case "Status":
                        AddNullable(command, "@Status", NullIfBlank(query.Status));
                        break;
                    case "OrderStatus":
                        AddNullable(command, "@OrderStatus", NullIfBlank(query.OrderStatus));
                        break;
                    case "PaymentStatus":
                        AddNullable(command, "@PaymentStatus", NullIfBlank(query.PaymentStatus));
                        break;
                    case "OrderType":
                        AddNullable(command, "@OrderType", NullIfBlank(query.OrderType));
                        break;
                    case "PaymentMethod":
                        AddNullable(command, "@PaymentMethod", NullIfBlank(query.PaymentMethod));
                        break;
                    case "StockStatus":
                        AddNullable(command, "@StockStatus", NullIfBlank(query.StockStatus));
                        break;
                    case "VerificationStatus":
                        AddNullable(command, "@VerificationStatus", NullIfBlank(query.VerificationStatus));
                        break;
                }
            }
        }

        private async Task<string?> ResolveScopedUserIdAsync(
            ReportDefinition definition,
            ReportQuery query,
            AccessContext access)
        {
            if (!access.IsAdmin)
                return access.UserId;

            var username = NullIfBlank(query.Username);
            if (username == null)
                return null;

            return await ResolveUserIdAsync(username, definition.ExpectedRole);
        }

        private static string? ResolveVendorSearch(ReportQuery query, AccessContext access)
        {
            if (!access.IsAdmin)
                return access.Username;
            return NullIfBlank(query.Username);
        }

        private async Task<string?> ResolveMentorUserNameAsync(ReportQuery query, AccessContext access)
        {
            if (!access.IsAdmin)
                return access.Username;

            var username = NullIfBlank(query.Username);
            if (username == null)
                throw new InvalidOperationException("Mentor username is required.");

            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == username || u.UserName == username);

            if (user == null)
                throw new InvalidOperationException($"No user matched '{username}'.");

            var role = RoleNormalizer.Normalize(await _roleService.GetUserRoleAsync(user.Id));
            if (!string.Equals(role, AppRoles.Mentor, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"'{user.UserName}' is not a Mentor account.");

            return user.UserName;
        }

        private static string? ResolveRoleName(ReportDefinition definition, ReportQuery query, AccessContext access)
        {
            if (!access.IsAdmin && definition.ForceOwnRole)
                return access.Role;
            return NullIfBlank(query.RoleName);
        }

        private async Task<string> ResolveUserIdAsync(string usernameOrId, string? expectedRole)
        {
            var value = usernameOrId.Trim();
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == value || u.UserName == value);

            if (user == null)
                throw new InvalidOperationException($"No user matched '{value}'.");

            if (!string.IsNullOrWhiteSpace(expectedRole))
            {
                var role = RoleNormalizer.Normalize(await _roleService.GetUserRoleAsync(user.Id));
                if (!string.Equals(role, expectedRole, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"'{user.UserName}' is not a {expectedRole} account.");
            }

            return user.Id;
        }

        private static List<Dictionary<string, object?>> ScopeRows(
            ReportDefinition definition,
            List<Dictionary<string, object?>> rows,
            AccessContext access)
        {
            if (access.IsAdmin || !definition.PostFilterByUser)
                return rows;

            return rows.Where(row => RowBelongsToUser(row, access)).ToList();
        }

        private static bool RowBelongsToUser(Dictionary<string, object?> row, AccessContext access)
        {
            var keys = new[]
            {
                "ProviderUserId", "VendorUserId", "CourierUserId", "MarketingUserId",
                "BuyerUserId", "RequesterUserId", "TargetUserId", "FromUserId",
                "ProviderUserName", "VendorUserName", "CourierUserName", "MarketingUserName",
                "BuyerUserName", "RequesterUserName", "TargetUserName", "FromUserName", "UserName"
            };

            foreach (var key in keys)
            {
                if (!row.TryGetValue(key, out var value) || value == null)
                    continue;
                var text = Convert.ToString(value)?.Trim();
                if (string.Equals(text, access.UserId, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(text, access.Username, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static void NormalizeQuery(ReportDefinition definition, ReportQuery query, AccessContext access)
        {
            if (!access.IsAdmin)
            {
                query.Username = access.Username;
                query.SummaryOnly = false;
            }

            if (definition.Monthly)
            {
                var anchor = query.FromDate?.Date ?? DateTime.UtcNow.Date;
                query.FromDate = new DateTime(anchor.Year, anchor.Month, 1);
                query.ToDate = query.FromDate.Value.AddMonths(1).AddDays(-1);
            }
            else
            {
                if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
                    throw new InvalidOperationException("FromDate cannot be later than ToDate.");
            }

            if (definition.ForceOwnRole || definition.Key is "service-listings" or "inquiries" or "favorites" or "ratings")
            {
                var roleName = NullIfBlank(query.RoleName);
                if (roleName != null
                    && !string.Equals(roleName, AppRoles.Marketing, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(roleName, AppRoles.Courier, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("RoleName must be Marketing or Courier.");
                }
            }

            if (definition.Key == "inquiries")
            {
                var status = NullIfBlank(query.Status);
                if (status != null
                    && status is not ("Open" or "Replied" or "Closed"))
                {
                    throw new InvalidOperationException("Status must be Open, Replied, or Closed.");
                }
            }
        }

        private static List<string> FallbackColumnsFor(ReportDefinition definition, ReportQuery query)
        {
            if (definition.Key == "ratings" && query.ShowReviewDetails == true)
            {
                return new List<string>
                {
                    "ReviewId", "ProviderUserId", "ProviderUserName", "ProviderRole",
                    "ReviewerUserId", "ReviewerUserName", "Rating", "Comment", "CreatedAt"
                };
            }

            return definition.FallbackColumns.ToList();
        }

        private async Task<AccessContext> ResolveAccessAsync(string userId)
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new InvalidOperationException("Signed-in user was not found.");

            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);
            var role = isSuperAdmin
                ? AppRoles.Admin
                : RoleNormalizer.Normalize(await _roleService.GetUserRoleAsync(userId));

            return new AccessContext(user.Id, user.UserName ?? string.Empty, role, isSuperAdmin || role == AppRoles.Admin);
        }

        private static ReportDefinition FindDefinition(string reportKey, AccessContext access)
        {
            var key = (reportKey ?? string.Empty).Trim();
            var definition = Catalog.FirstOrDefault(item =>
                string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));

            if (definition == null || !FypReportKeys.Contains(definition.Key))
                throw new InvalidOperationException("Unknown report.");
            if (!CanAccess(definition, access))
                throw new InvalidOperationException("You cannot open this report.");

            return definition;
        }

        private static bool CanAccess(ReportDefinition definition, AccessContext access)
        {
            if (access.IsAdmin)
                return true;
            return definition.Roles.Contains(access.Role, StringComparer.OrdinalIgnoreCase);
        }

        private static ReportCatalogItemDto ToCatalogDto(ReportDefinition definition) => new()
        {
            Key = definition.Key,
            Title = definition.Title,
            Description = definition.Description,
            Monthly = definition.Monthly,
            UsernameFilter = definition.UsernameFilter,
            UsernameLabel = definition.UsernameLabel,
            UsernamePlaceholder = definition.UsernamePlaceholder,
            Filters = definition.Filters.Select(filter => new ReportFilterDto
            {
                Key = filter.Key,
                Label = filter.Label,
                Type = filter.Type,
                Options = filter.Options.ToList()
            }).ToList()
        };

        private static bool HasErrorShape(SqlDataReader reader)
        {
            var names = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return names.Contains("ErrorMessage") && names.Contains("Success");
        }

        private static string? ReadString(SqlDataReader reader, string column)
        {
            try
            {
                var ordinal = reader.GetOrdinal(column);
                return reader.IsDBNull(ordinal) ? null : Convert.ToString(reader.GetValue(ordinal));
            }
            catch (IndexOutOfRangeException)
            {
                return null;
            }
        }

        private static object? NormalizeValue(object value) => value switch
        {
            DateTime date => date,
            DateTimeOffset dto => dto.UtcDateTime,
            Guid guid => guid.ToString(),
            byte[] => null,
            _ => value
        };

        private static void AddNullable(SqlCommand command, string name, string? value)
        {
            command.Parameters.Add(new SqlParameter(name, SqlDbType.NVarChar, 450)
            {
                Value = string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim()
            });
        }

        private static void AddDate(SqlCommand command, string name, DateTime? value)
        {
            command.Parameters.Add(new SqlParameter(name, SqlDbType.Date)
            {
                Value = value.HasValue ? value.Value.Date : DBNull.Value
            });
        }

        private static void AddBit(SqlCommand command, string name, bool? value)
        {
            command.Parameters.Add(new SqlParameter(name, SqlDbType.Bit)
            {
                Value = value.HasValue ? value.Value : DBNull.Value
            });
        }

        private static void AddTinyInt(SqlCommand command, string name, bool? value)
        {
            command.Parameters.Add(new SqlParameter(name, SqlDbType.TinyInt)
            {
                Value = value.HasValue ? (byte)(value.Value ? 1 : 0) : DBNull.Value
            });
        }

        private static string? NullIfBlank(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static string SanitizeSheetName(string title)
        {
            var cleaned = new string((title ?? "Report").Where(ch => ch != ':' && ch != '\\' && ch != '/' && ch != '?' && ch != '*' && ch != '[' && ch != ']').ToArray());
            if (cleaned.Length == 0) cleaned = "Report";
            return cleaned.Length <= 31 ? cleaned : cleaned[..31];
        }

        private static string Humanize(string column)
        {
            if (string.IsNullOrWhiteSpace(column)) return column;
            var chars = new List<char> { column[0] };
            for (var i = 1; i < column.Length; i++)
            {
                if (char.IsUpper(column[i]) && !char.IsUpper(column[i - 1]))
                    chars.Add(' ');
                chars.Add(column[i] == '_' ? ' ' : column[i]);
            }
            return new string(chars.ToArray()).Replace("  ", " ").Trim();
        }

        private static XLCellValue FormatExcelValue(object? value) => value switch
        {
            null => string.Empty,
            DateTime date => date,
            bool flag => flag,
            byte or sbyte or short or ushort or int or uint or long or ulong => Convert.ToInt64(value),
            float or double or decimal => Convert.ToDouble(value),
            _ => Convert.ToString(value) ?? string.Empty
        };

        private sealed record AccessContext(string UserId, string Username, string Role, bool IsAdmin);

        private sealed class ReportDefinition
        {
            public string Key { get; init; } = string.Empty;
            public string Title { get; init; } = string.Empty;
            public string Description { get; init; } = string.Empty;
            public string Procedure { get; init; } = string.Empty;
            public string[] Roles { get; init; } = Array.Empty<string>();
            public string[] Parameters { get; init; } = Array.Empty<string>();
            public string[] FallbackColumns { get; init; } = Array.Empty<string>();
            public ReportFilterDto[] Filters { get; init; } = Array.Empty<ReportFilterDto>();
            public bool Monthly { get; init; }
            public bool UsernameFilter { get; init; } = true;
            public string UsernameLabel { get; init; } = "Username";
            public string UsernamePlaceholder { get; init; } = "amna.salman";
            public string? ExpectedRole { get; init; }
            public bool ForceOwnRole { get; init; }
            public bool PostFilterByUser { get; init; }
        }

        private static readonly ReportDefinition[] Catalog =
        {
            // ---- FYP-visible reports ----
            new()
            {
                Key = "pending-verification",
                Title = "Pending verification",
                Description = "Accounts waiting for admin review.",
                Procedure = "dbo.SP_REPORT_PENDING_VERIFICATION_QUEUE",
                Roles = Array.Empty<string>(),
                Parameters = new[] { "RoleName", "VerificationStatus" },
                UsernameFilter = false,
                Filters = new[]
                {
                    new ReportFilterDto { Key = "roleName", Label = "Role", Type = "select", Options = new() { "Entrepreneur", "Mentor", "Vendor", "Marketing", "Courier", "Admin" } },
                    new ReportFilterDto { Key = "verificationStatus", Label = "Verification status", Type = "select", Options = new() { "Pending", "Submitted" } }
                }
            },
            new()
            {
                Key = "connection-requests",
                Title = "Connection requests",
                Description = "Requests by status and date range.",
                Procedure = "dbo.SP_REPORT_CONNECTION_REQUESTS_BY_STATUS",
                Roles = new[] { AppRoles.Entrepreneur, AppRoles.Mentor, AppRoles.Vendor, AppRoles.Marketing, AppRoles.Courier },
                Parameters = new[] { "Status", "FromDate", "ToDate", "SummaryOnly" },
                UsernameFilter = false,
                PostFilterByUser = true,
                Filters = new[]
                {
                    new ReportFilterDto { Key = "status", Label = "Status", Type = "select", Options = new() { "Pending", "Accepted", "Declined", "Cancelled" } },
                    new ReportFilterDto { Key = "summaryOnly", Label = "Summary only", Type = "bool" }
                }
            },
            new()
            {
                Key = "incomplete-profiles",
                Title = "Incomplete profiles",
                Description = "Users who signed up but have not completed their profile.",
                Procedure = "dbo.SP_REPORT_INCOMPLETE_PROFILES",
                Roles = Array.Empty<string>(),
                Parameters = new[] { "RoleName", "FromDate", "ToDate" },
                UsernameFilter = false,
                FallbackColumns = new[]
                {
                    "UserName", "FullName", "Email", "RoleName", "IsActive", "IsVerified",
                    "IsProfileComplete", "VerificationStatus", "RegisteredOn", "ProfileUpdatedOn"
                },
                Filters = new[]
                {
                    new ReportFilterDto { Key = "roleName", Label = "Role", Type = "select", Options = new() { "Entrepreneur", "Mentor", "Vendor", "Marketing", "Courier", "Admin" } }
                }
            },
            new()
            {
                Key = "vendor-sales",
                Title = "Product sales",
                Description = "Paid marketplace totals by vendor.",
                Procedure = "dbo.SP_REPORT_VENDOR_SALES",
                Roles = new[] { AppRoles.Vendor },
                Parameters = new[] { "VendorUserId", "FromDate", "ToDate", "PaidOnly" },
                ExpectedRole = AppRoles.Vendor,
                UsernameLabel = "Vendor username",
                UsernamePlaceholder = "bilal.pasha",
                Filters = new[]
                {
                    new ReportFilterDto { Key = "paidOnly", Label = "Paid orders only", Type = "bool" }
                }
            },
            new()
            {
                Key = "monthly-orders",
                Title = "Monthly orders",
                Description = "Vendor orders for one calendar month.",
                Procedure = "dbo.SP_REPORT_MONTHLY_ORDERS",
                Roles = new[] { AppRoles.Vendor },
                Parameters = new[] { "Year", "Month", "VendorSearch" },
                Monthly = true,
                ExpectedRole = AppRoles.Vendor,
                UsernameLabel = "Vendor username",
                UsernamePlaceholder = "bilal.pasha"
            },
            new()
            {
                Key = "stock-balance",
                Title = "Stock balance",
                Description = "Current inventory for vendor products.",
                Procedure = "dbo.SP_REPORT_STOCK_BALANCE",
                Roles = new[] { AppRoles.Vendor },
                Parameters = new[] { "VendorUserId", "StockStatus", "VendorSearch" },
                ExpectedRole = AppRoles.Vendor,
                UsernameLabel = "Vendor username",
                UsernamePlaceholder = "bilal.pasha",
                Filters = new[]
                {
                    new ReportFilterDto { Key = "stockStatus", Label = "Stock status", Type = "select", Options = new() { "In Stock", "Low Stock", "Out of Stock", "Not Managed" } }
                }
            },
            new()
            {
                Key = "order-status",
                Title = "Order status",
                Description = "Orders filtered by status, payment, and dates.",
                Procedure = "dbo.SP_REPORT_ORDER_STATUS",
                Roles = new[] { AppRoles.Vendor, AppRoles.Mentor, AppRoles.Marketing, AppRoles.Courier, AppRoles.Entrepreneur },
                Parameters = new[] { "OrderStatus", "PaymentStatus", "FromDate", "ToDate" },
                UsernameFilter = false,
                PostFilterByUser = true,
                Filters = new[]
                {
                    new ReportFilterDto { Key = "orderStatus", Label = "Order status", Type = "select", Options = new() { "Draft", "Pending", "Processing", "Paid", "OutForDelivery", "Completed", "Cancelled", "Expired" } },
                    new ReportFilterDto { Key = "paymentStatus", Label = "Payment status", Type = "select", Options = new() { "Pending", "PendingCollection", "CashOnDelivery", "PendingVerification", "CheckoutStarted", "Paid", "Rejected", "Failed", "Declined", "Refunded" } }
                }
            },
            new()
            {
                Key = "payment-status",
                Title = "Payment status",
                Description = "Orders by payment status and payment method.",
                Procedure = "dbo.SP_REPORT_PAYMENT_STATUS",
                Roles = new[] { AppRoles.Vendor, AppRoles.Mentor, AppRoles.Marketing, AppRoles.Courier, AppRoles.Entrepreneur },
                Parameters = new[] { "FromDate", "ToDate", "PaymentStatus", "PaymentMethod" },
                UsernameFilter = false,
                PostFilterByUser = true,
                FallbackColumns = new[]
                {
                    "OrderId", "OrderNumber", "BuyerUserName", "BuyerName", "ProviderUserName", "ProviderName",
                    "ProviderRole", "OrderType", "ListingTitle", "TotalAmount", "PaymentMethod",
                    "PaymentStatus", "OrderStatus", "CreatedDate"
                },
                Filters = new[]
                {
                    new ReportFilterDto { Key = "paymentStatus", Label = "Payment status", Type = "select", Options = new() { "Pending", "PendingCollection", "CashOnDelivery", "PendingVerification", "CheckoutStarted", "Paid", "Rejected", "Failed", "Declined", "Refunded" } },
                    new ReportFilterDto { Key = "paymentMethod", Label = "Payment method", Type = "select", Options = new() { "COD", "IBFT", "Stripe", "ManualProof" } }
                }
            },
            new()
            {
                Key = "mentor-sessions",
                Title = "Mentor sessions",
                Description = "Booked mentoring sessions for one mentor over a date range.",
                Procedure = "dbo.SP_REPORT_MENTOR_SESSIONS",
                Roles = new[] { AppRoles.Mentor },
                Parameters = new[] { "MentorUserName", "FromDate", "ToDate" },
                ExpectedRole = AppRoles.Mentor,
                UsernameLabel = "Mentor username",
                UsernamePlaceholder = "sara.mentor",
                FallbackColumns = new[]
                {
                    "SessionId", "MentorUserName", "EntrepreneurUserName", "EntrepreneurName",
                    "EntrepreneurEmail", "SessionDateTime", "SessionDate", "SessionStatus",
                    "SessionNotes", "BookedOn"
                }
            },
            new()
            {
                Key = "mentor-upcoming-sessions",
                Title = "Upcoming sessions",
                Description = "Future mentoring sessions that are not cancelled or completed.",
                Procedure = "dbo.SP_REPORT_MENTOR_UPCOMING_SESSIONS",
                Roles = new[] { AppRoles.Mentor },
                Parameters = new[] { "MentorUserName", "FromDate", "ToDate" },
                ExpectedRole = AppRoles.Mentor,
                UsernameLabel = "Mentor username",
                UsernamePlaceholder = "sara.mentor",
                FallbackColumns = new[]
                {
                    "MentorUserName", "EntrepreneurUserName", "EntrepreneurName",
                    "EntrepreneurEmail", "SessionDateTime", "SessionDate", "SessionStatus",
                    "SessionNotes", "BookedOn"
                }
            },

            // ---- Hidden from FYP catalog; kept for later ----
            new()
            {
                Key = "sales",
                Title = "Sales ledger",
                Description = "Marketplace and mentoring orders.",
                Procedure = "dbo.SP_REPORT_SALES",
                Roles = new[] { AppRoles.Vendor, AppRoles.Mentor, AppRoles.Marketing, AppRoles.Courier },
                Parameters = new[] { "FromDate", "ToDate", "OrderType", "PaymentMethod", "PaidOnly" },
                UsernameFilter = false,
                PostFilterByUser = true,
                Filters = new[]
                {
                    new ReportFilterDto { Key = "orderType", Label = "Order type", Type = "select", Options = new() { "Marketplace", "Mentoring", "Listing" } },
                    new ReportFilterDto { Key = "paymentMethod", Label = "Payment method", Type = "select", Options = new() { "COD", "IBFT", "Stripe", "ManualProof" } },
                    new ReportFilterDto { Key = "paidOnly", Label = "Paid orders only", Type = "bool" }
                }
            },
            new()
            {
                Key = "service-listings",
                Title = "Service listings",
                Description = "Marketing and courier packages.",
                Procedure = "dbo.SP_REPORT_SERVICE_LISTINGS",
                Roles = new[] { AppRoles.Marketing, AppRoles.Courier },
                Parameters = new[] { "ProviderUserId", "RoleName", "IsActive" },
                ForceOwnRole = true,
                UsernameLabel = "Provider username",
                FallbackColumns = new[]
                {
                    "ListingId", "ProviderUserId", "ProviderUserName", "ProviderName", "RoleName",
                    "Title", "Category", "Domain", "BasePrice", "PriceUnit", "IsActive",
                    "SavedAsDraft", "CreatedAt", "UpdatedAt"
                },
                Filters = new[]
                {
                    new ReportFilterDto { Key = "roleName", Label = "Role", Type = "select", Options = new() { "Marketing", "Courier" } },
                    new ReportFilterDto { Key = "isActive", Label = "Active", Type = "bool" }
                }
            },
            new()
            {
                Key = "inquiries",
                Title = "Inquiries",
                Description = "Inquiries received by marketing and courier providers.",
                Procedure = "dbo.SP_REPORT_INQUIRIES",
                Roles = new[] { AppRoles.Marketing, AppRoles.Courier },
                Parameters = new[] { "ProviderUserId", "RoleName", "Status", "FromDate", "ToDate" },
                ForceOwnRole = true,
                UsernameLabel = "Provider username",
                FallbackColumns = new[]
                {
                    "InquiryId", "Subject", "Category", "Status", "CreatedAt", "FromUserId",
                    "FromUserName", "ProviderUserId", "ProviderUserName", "RoleName", "ReplyCount"
                },
                Filters = new[]
                {
                    new ReportFilterDto { Key = "roleName", Label = "Role", Type = "select", Options = new() { "Marketing", "Courier" } },
                    new ReportFilterDto { Key = "status", Label = "Status", Type = "select", Options = new() { "Open", "Replied", "Closed" } }
                }
            },
            new()
            {
                Key = "favorites",
                Title = "Favorites",
                Description = "Bookmarks received by marketing and courier providers.",
                Procedure = "dbo.SP_REPORT_FAVORITES",
                Roles = new[] { AppRoles.Marketing, AppRoles.Courier },
                Parameters = new[] { "ProviderUserId", "RoleName", "FromDate", "ToDate" },
                ForceOwnRole = true,
                UsernameLabel = "Provider username",
                FallbackColumns = new[]
                {
                    "BookmarkId", "CreatedAt", "ProviderUserId", "ProviderUserName", "RoleName",
                    "BookmarkedByUserId", "BookmarkedByUserName", "BookmarkedByName"
                },
                Filters = new[]
                {
                    new ReportFilterDto { Key = "roleName", Label = "Role", Type = "select", Options = new() { "Marketing", "Courier" } }
                }
            },
            new()
            {
                Key = "ratings",
                Title = "Ratings",
                Description = "Rating summary or individual reviews.",
                Procedure = "dbo.SP_REPORT_RATINGS",
                Roles = new[] { AppRoles.Marketing, AppRoles.Courier },
                Parameters = new[] { "ProviderUserId", "RoleName", "ShowReviewDetails" },
                ForceOwnRole = true,
                UsernameLabel = "Provider username",
                FallbackColumns = new[]
                {
                    "ProviderUserId", "ProviderUserName", "ProviderName", "RoleName",
                    "AverageRating", "ReviewCount", "StoredReviewRows"
                },
                Filters = new[]
                {
                    new ReportFilterDto { Key = "roleName", Label = "Role", Type = "select", Options = new() { "Marketing", "Courier" } },
                    new ReportFilterDto { Key = "showReviewDetails", Label = "Show review details", Type = "bool" }
                }
            },
            new()
            {
                Key = "courier-assignments",
                Title = "Delivery assignments",
                Description = "Orders assigned to a courier.",
                Procedure = "dbo.SP_REPORT_COURIER_DELIVERY_ASSIGNMENTS",
                Roles = new[] { AppRoles.Courier },
                Parameters = new[] { "CourierUserId", "FromDate", "ToDate" },
                ExpectedRole = AppRoles.Courier,
                UsernameLabel = "Courier username",
                FallbackColumns = new[]
                {
                    "ORDER_ID", "ORDER_NUMBER", "CREATED_DATE", "CourierUserId", "CourierUserName",
                    "BuyerUserName", "VendorUserName", "LISTING_TITLE", "TOTAL_AMOUNT", "OrderStatus",
                    "PAYMENT_STATUS", "FULFILLMENT_STATUS", "IS_OUT_FOR_DELIVERY", "OUT_FOR_DELIVERY_AT",
                    "IS_RECEIVED", "RECEIVED_AT", "SHIPPING_ADDRESS"
                }
            },
            new()
            {
                Key = "courier-out-for-delivery",
                Title = "Out for delivery",
                Description = "Orders currently out for delivery.",
                Procedure = "dbo.SP_REPORT_COURIER_OUT_FOR_DELIVERY",
                Roles = new[] { AppRoles.Courier },
                Parameters = new[] { "CourierUserId", "FromDate", "ToDate" },
                ExpectedRole = AppRoles.Courier,
                UsernameLabel = "Courier username",
                FallbackColumns = new[]
                {
                    "ORDER_ID", "ORDER_NUMBER", "CREATED_DATE", "CourierUserId", "CourierUserName",
                    "BuyerUserName", "VendorUserName", "LISTING_TITLE", "TOTAL_AMOUNT", "OrderStatus",
                    "FULFILLMENT_STATUS", "IS_OUT_FOR_DELIVERY", "OUT_FOR_DELIVERY_AT", "SHIPPING_ADDRESS"
                }
            },
            new()
            {
                Key = "courier-delivered",
                Title = "Delivered orders",
                Description = "Completed courier deliveries.",
                Procedure = "dbo.SP_REPORT_COURIER_DELIVERED_ORDERS",
                Roles = new[] { AppRoles.Courier },
                Parameters = new[] { "CourierUserId", "FromDate", "ToDate" },
                ExpectedRole = AppRoles.Courier,
                UsernameLabel = "Courier username",
                FallbackColumns = new[]
                {
                    "ORDER_ID", "ORDER_NUMBER", "CREATED_DATE", "CourierUserId", "CourierUserName",
                    "BuyerUserName", "VendorUserName", "LISTING_TITLE", "TOTAL_AMOUNT", "OrderStatus",
                    "FULFILLMENT_STATUS", "IS_RECEIVED", "RECEIVED_AT", "DeliveredOn", "SHIPPING_ADDRESS"
                }
            },
            new()
            {
                Key = "marketing-package-interest",
                Title = "Package interest",
                Description = "Marketing packages with inquiry, order, and bookmark interest.",
                Procedure = "dbo.SP_REPORT_MARKETING_PACKAGE_INTEREST",
                Roles = new[] { AppRoles.Marketing },
                Parameters = new[] { "MarketingUserId", "FromDate", "ToDate" },
                ExpectedRole = AppRoles.Marketing,
                UsernameLabel = "Marketing username",
                FallbackColumns = new[]
                {
                    "ListingId", "PackageTitle", "Category", "BasePrice", "IsActive",
                    "MarketingUserId", "MarketingUserName", "MarketingName",
                    "InquiryCount", "OrderCount", "PaidOrderCount", "BookmarkCount"
                }
            }
        };
    }
}
