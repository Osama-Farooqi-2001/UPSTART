using System.Text.Json.Serialization;
using Upstart.Constants;

namespace Upstart.Models.Platform
{
    public class SearchSuggestionDto
    {
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string Role { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string? Domain { get; set; }
        public decimal AverageRating { get; set; }
        public string Label { get; set; } = string.Empty;
        public string MatchType { get; set; } = "provider";
    }

    public class SearchServiceItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Domain { get; set; }
        public decimal BasePrice { get; set; }
        public string PriceUnit { get; set; } = "project";
        public int? DeliveryDays { get; set; }
        public List<SearchPricingTierDto> PricingTiers { get; set; } = new();
    }

    public class SearchPricingTierDto
    {
        public string TierName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DeliveryDays { get; set; }
        public List<string> Features { get; set; } = new();
    }

    public class SearchProviderResultDto
    {
        public string UserId { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string Role { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? Category { get; set; }
        public string? Domain { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public string? ProfileImageUrl { get; set; }
        public bool IsVerified { get; set; }
        public string VerificationStatus { get; set; } = EffectiveVerificationStatus.Unverified;
        public decimal MinPrice { get; set; }
        public List<string> MatchReasons { get; set; } = new();
        public List<SearchServiceItemDto> Services { get; set; } = new();
        public List<SearchServiceItemDto> MatchedServices { get; set; } = new();
    }

    public class SearchFiltersDto
    {
        public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> Domains { get; set; } = Array.Empty<string>();
    }

    public class NotificationListItemDto
    {
        public int Id { get; set; }
        public int NotificationId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
        public DateTime DeliveredAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class UpdateProfileRequest
    {
        public string? Bio { get; set; }
        public string? DisplayPhone { get; set; }

        /// <summary>Alias accepted from React clients that send <c>phone</c>.</summary>
        public string? Phone { get; set; }

        public string? Domain { get; set; }
        public string? Category { get; set; }
        public decimal? HourlyRate { get; set; }
        public string? NtnNumber { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? MiddleName { get; set; }
        public string? Address { get; set; }
        public string? Address2 { get; set; }

        /// <summary>CNIC number. JSON name is <c>cnic</c> (case-insensitive).</summary>
        public string? Cnic { get; set; }

        public DateTime? DateOfBirth { get; set; }

        [JsonIgnore]
        public string? ResolvedPhone =>
            !string.IsNullOrWhiteSpace(DisplayPhone) ? DisplayPhone
            : !string.IsNullOrWhiteSpace(Phone) ? Phone
            : null;

        [JsonIgnore]
        public string? ResolvedCnic =>
            string.IsNullOrWhiteSpace(Cnic) ? null : Cnic.Trim();
    }

    public class ProfileRequirementsDto
    {
        public string Role { get; set; } = string.Empty;
        public bool ProfileCompleted { get; set; }
        public bool RequiresNtn { get; set; }

        /// <summary>Vendor-only: domain + service (category) on Complete Profile.</summary>
        public bool RequiresVendorServiceFields { get; set; }

        public bool AllowsBankDetails { get; set; }

        /// <summary>Marketing / Courier store a placeholder CNIC and hide the CNIC textbox.</summary>
        public bool UsesPlaceholderCnic { get; set; }

        /// <summary>False for Marketing / Courier (placeholder CNIC is applied server-side).</summary>
        public bool RequiresCnicNumber { get; set; } = true;

        public bool SkipsCompletion { get; set; }
        public IReadOnlyList<string> RequiredFields { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> OptionalFields { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> BusinessFields { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> MissingFields { get; set; } = Array.Empty<string>();
    }

    /// <summary>Safe public profile — never includes identity/financial/private documents.</summary>
    public class PublicProfileDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? ProfileImageUrl { get; set; }
        public string? BannerImageUrl { get; set; }

        /// <summary>Account verification (Users.IsVerified, not the document workflow).</summary>
        public bool IsVerified { get; set; }

        /// <summary>Verified, Rejected, or Unverified.</summary>
        public string VerificationStatus { get; set; } = EffectiveVerificationStatus.Unverified;

        /// <summary>
        /// Present for authenticated viewers only. Unauthenticated responses omit relationship data.
        /// </summary>
        public string? ConnectionStatus { get; set; }

        /// <summary>Lowest priced package / session price (public commercial surface).</summary>
        public decimal? MinPrice { get; set; }

        /// <summary>Bookable service packages (title, price, sessions).</summary>
        public IReadOnlyList<PublicPackageDto> Packages { get; set; } = Array.Empty<PublicPackageDto>();
    }

    public class PublicPackageDto
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string? PriceUnit { get; set; }
        /// <summary>Session count for mentor packages (stored as DeliveryDays on the backing tier).</summary>
        public int Sessions { get; set; }
    }

    public class PrivateProfileDto
    {
        public string UserId { get; set; } = string.Empty;
        public string? Username { get; set; }
        public string? Email { get; set; }
        public string? FirstName { get; set; }
        public string? MiddleName { get; set; }
        public string? LastName { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Cnic { get; set; }
        public string Role { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? ProfileImageUrl { get; set; }
        public string? CnicFrontDocumentUrl { get; set; }
        public string? CnicBackDocumentUrl { get; set; }
        public string? NtnNumber { get; set; }
        public bool IsProfileComplete { get; set; }
        public bool RequiresProfileCompletion { get; set; }
        public IReadOnlyList<string> MissingFields { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> RequiredFields { get; set; } = Array.Empty<string>();
        public bool RequiresNtn { get; set; }
        public bool RequiresVendorServiceFields { get; set; }
        public bool AllowsBankDetails { get; set; }
        public DateTime? ProfileCompletedAt { get; set; }
    }

    public class BankAccountRequest
    {
        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(200)]
        public string AccountTitle { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(150)]
        public string BankName { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(50)]
        public string AccountNumber { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(50)]
        public string Iban { get; set; } = string.Empty;
    }

    public class BankAccountDto
    {
        public string AccountTitle { get; set; } = string.Empty;
        public string BankName { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public string Iban { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public bool IsLocked { get; set; }
        public DateTime? LockedAt { get; set; }
    }

    public class CreateNotificationRequest
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? TargetRole { get; set; }
        public string? TargetUserId { get; set; }
        public string? ActionUrl { get; set; }
        public List<string>? TargetUserIds { get; set; }
    }

    public class CreateServiceOfferingRequest
    {
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Domain { get; set; }
        public decimal BasePrice { get; set; }

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        public string PriceUnit { get; set; } = "project";

        [JsonPropertyName("unit")]
        public string? Unit { get; set; }

        [JsonPropertyName("sessions")]
        public int Sessions { get; set; }

        [JsonPropertyName("sessionCount")]
        public int SessionCount { get; set; }

        [JsonPropertyName("deliveryDays")]
        public int DeliveryDays { get; set; }

        public List<string>? Features { get; set; }

        /// <summary>true = draft (saved_asdraft=1); false = publish.</summary>
        public bool SavedAsDraft { get; set; } = true;
        public List<PricingTierRequest>? PricingTiers { get; set; }

        [JsonIgnore]
        public string ResolvedTitle =>
            !string.IsNullOrWhiteSpace(Title) ? Title.Trim()
            : !string.IsNullOrWhiteSpace(Name) ? Name.Trim()
            : string.Empty;

        [JsonIgnore]
        public decimal ResolvedPrice => BasePrice > 0 ? BasePrice : Price;

        [JsonIgnore]
        public int ResolvedSessions
        {
            get
            {
                if (Sessions > 0) return Sessions;
                if (SessionCount > 0) return SessionCount;
                if (DeliveryDays > 0) return DeliveryDays;
                var fromTier = PricingTiers?
                    .Select(t => t.DeliveryDays > 0 ? t.DeliveryDays : t.Sessions)
                    .FirstOrDefault(v => v > 0) ?? 0;
                return fromTier;
            }
        }
    }

    public class PricingTierRequest
    {
        public string TierName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }

        [JsonPropertyName("deliveryDays")]
        public int DeliveryDays { get; set; }

        [JsonPropertyName("sessions")]
        public int Sessions { get; set; }

        public List<string>? Features { get; set; }
    }

    public class UpdatePricingRequest
    {
        public List<CreateServiceOfferingRequest>? Items { get; set; }

        [JsonPropertyName("saved_asdraft")]
        public int? SavedAsDraftFlag { get; set; }

        public bool? SavedAsDraft { get; set; }

        [JsonIgnore]
        public bool ResolveSavedAsDraft =>
            SavedAsDraft == true
            || SavedAsDraftFlag == 1;
    }

    public class CancelBookingRequest
    {
        public string? Reason { get; set; }
    }

    public class SetBookingMeetingLinkRequest
    {
        /// <summary>HTTPS meeting URL. Empty / null clears the link.</summary>
        public string? MeetingUrl { get; set; }
    }

    public class RescheduleBookingRequest
    {
        public DateTime ScheduledAt { get; set; }
        public DateTime? Date { get; set; }
        public string? Time { get; set; }

        /// <summary>Optional reason shown in notes / email.</summary>
        public string? Notes { get; set; }
        public string? Reason { get; set; }
    }

    public class CreateBookingRequest
    {
        [JsonPropertyName("mentorUserId")]
        public string MentorUserId { get; set; } = string.Empty;

        [JsonPropertyName("mentorId")]
        public string? MentorId { get; set; }

        public DateTime ScheduledAt { get; set; }
        public DateTime? Date { get; set; }
        public string? Time { get; set; }
        public string? Notes { get; set; }

        /// <summary>Selected mentor service package / offering id (required for paid packages).</summary>
        [JsonPropertyName("packageId")]
        public string? PackageId { get; set; }

        /// <summary>IBFT | Stripe/Card only for sessions (defaults to IBFT). COD is not allowed.</summary>
        public string? PaymentMethod { get; set; }

        [JsonIgnore]
        public string ResolvedMentorUserId =>
            !string.IsNullOrWhiteSpace(MentorUserId) ? MentorUserId.Trim()
            : !string.IsNullOrWhiteSpace(MentorId) ? MentorId.Trim()
            : string.Empty;
    }

    /// <summary>Mentor's IBFT bank details shown to the buyer on the booking checkout page.</summary>
    public class BookingPaymentInstructionsDto
    {
        public string? AccountTitle { get; set; }
        public string? BankName { get; set; }
        public string? AccountNumber { get; set; }
        public string? Iban { get; set; }

        /// <summary>Reference the buyer should quote in the transfer.</summary>
        public string Reference { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;
    }

    /// <summary>
    /// Booking + its IBFT payment order. Returned by <c>POST /api/bookings/mentor</c> and
    /// <c>GET /api/bookings/{id}/checkout</c> so the client can open the checkout / proof-upload page.
    /// </summary>
    public class BookingCheckoutDto
    {
        public int BookingId { get; set; }

        /// <summary>Null only for a free session (price 0), which is confirmed immediately.</summary>
        public int? OrderId { get; set; }
        public string? OrderNumber { get; set; }
        public string BookingStatus { get; set; } = string.Empty;
        public string? OrderStatus { get; set; }
        public string? PaymentStatus { get; set; }
        public string PaymentMethod { get; set; } = "IBFT";
        public string MentorUserId { get; set; } = string.Empty;
        public string? MentorName { get; set; }
        public DateTime ScheduledAt { get; set; }
        public DateTime EndsAt { get; set; }
        public int DurationMinutes { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "PKR";

        /// <summary>When the slot hold lapses unless a payment proof is uploaded (null once proof is uploaded / confirmed).</summary>
        public DateTime? ReservationExpiresAt { get; set; }

        public bool RequiresPayment { get; set; } = true;
        public BookingPaymentInstructionsDto? PaymentInstructions { get; set; }
        public List<object> PaymentProofs { get; set; } = new();
    }

    public class VerifyProfileRequest
    {
        public string UserId { get; set; } = string.Empty;
        public bool Approve { get; set; }
        public string? Notes { get; set; }
    }
}
