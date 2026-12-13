using Upstart.Entities.Providers;

namespace Upstart.Services.Search
{
    /// <summary>
    /// Shared builders for smart-search documents so every surface indexes the same
    /// person / business / city / category / domain fields.
    /// </summary>
    public static class SearchDocumentFactory
    {
        public sealed record MasterSearchFields(
            string? DisplayOrBusinessName,
            string? About,
            string? Keywords,
            string? Expertise,
            string? ProductTypes,
            string? Coverage,
            string? City,
            string? PrimaryCategory,
            string? PrimaryDomain,
            string? ImageUrl);

        public static string Join(params string?[] parts) =>
            string.Join(' ', parts
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p!.Trim()));

        public static string PersonName(
            string? firstName,
            string? middleName,
            string? lastName,
            params string?[] fallbacks)
        {
            var name = Join(firstName, middleName, lastName);
            if (name.Length > 0)
            {
                return name;
            }

            foreach (var fallback in fallbacks)
            {
                if (!string.IsNullOrWhiteSpace(fallback))
                {
                    return fallback.Trim();
                }
            }

            return string.Empty;
        }

        public static bool Contains(string? hay, string needle) =>
            !string.IsNullOrWhiteSpace(hay)
            && hay.Contains(needle, StringComparison.OrdinalIgnoreCase);

        /// <summary>In-memory candidate gate used before fuzzy ranking.</summary>
        public static bool MatchesTokenGate(NormalizedSearchQuery query, params string?[] fields)
        {
            if (!query.HasQuery)
            {
                return true;
            }

            return query.Tokens.Any(token =>
            {
                var prefix = token.Length >= 3 ? token[..3] : token;
                return fields.Any(field => Contains(field, token) || Contains(field, prefix));
            });
        }

        public static MasterSearchFields FromMentor(SetupMentorMaster? mentor)
        {
            if (mentor == null)
            {
                return EmptyMaster();
            }

            return new MasterSearchFields(
                mentor.DisplayName,
                mentor.About,
                mentor.SearchKeywords,
                mentor.ExpertiseAreas,
                mentor.IndustriesServed,
                mentor.Languages,
                mentor.City,
                mentor.PrimaryCategory,
                mentor.PrimaryDomain,
                mentor.ProfileImageUrl);
        }

        public static MasterSearchFields FromVendor(SetupVendorMaster? vendor)
        {
            if (vendor == null)
            {
                return EmptyMaster();
            }

            return new MasterSearchFields(
                vendor.BusinessName,
                vendor.About,
                vendor.SearchKeywords,
                null,
                vendor.ProductTypes,
                Join(vendor.DeliveryAreas, vendor.BusinessAddress),
                vendor.City,
                vendor.PrimaryCategory,
                vendor.PrimaryDomain,
                vendor.ProfileImageUrl);
        }

        public static MasterSearchFields FromMarketing(SetupMarketingMaster? agency)
        {
            if (agency == null)
            {
                return EmptyMaster();
            }

            return new MasterSearchFields(
                agency.AgencyName,
                agency.About,
                agency.SearchKeywords,
                agency.TargetIndustries,
                agency.TargetIndustries,
                agency.City,
                agency.City,
                agency.PrimaryCategory,
                agency.PrimaryDomain,
                agency.ProfileImageUrl);
        }

        public static MasterSearchFields FromCourier(SetupCouriorMaster? courier)
        {
            if (courier == null)
            {
                return EmptyMaster();
            }

            var coverage = Join(courier.CoverageCities, courier.CoverageAreas, courier.City);
            return new MasterSearchFields(
                courier.BusinessName,
                courier.About,
                courier.SearchKeywords,
                null,
                null,
                coverage,
                courier.City,
                courier.PrimaryCategory,
                courier.PrimaryDomain,
                courier.ProfileImageUrl);
        }

        public static string PreferredDisplayName(MasterSearchFields master, string personName) =>
            !string.IsNullOrWhiteSpace(master.DisplayOrBusinessName)
                ? master.DisplayOrBusinessName!.Trim()
                : personName;

        public static string BuildKeywords(
            MasterSearchFields master,
            string? profileDomain,
            string? userName,
            string? email,
            string? role,
            string? middleName = null,
            string? address = null,
            string? address2 = null) =>
            Join(
                master.DisplayOrBusinessName,
                master.Keywords,
                master.Expertise,
                master.PrimaryCategory,
                master.PrimaryDomain,
                profileDomain,
                master.City,
                master.Coverage,
                userName,
                email,
                role,
                middleName,
                address,
                address2);

        public static string BuildLocation(MasterSearchFields master, string? address = null, string? address2 = null) =>
            Join(master.City, master.Coverage, address, address2);

        private static MasterSearchFields EmptyMaster() =>
            new(null, null, null, null, null, null, null, null, null, null);
    }
}
