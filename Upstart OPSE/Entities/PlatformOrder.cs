using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("ORDER_MASTER")]
    public class PlatformOrder
    {
        [Key]
        [Column("ORDER_ID")]
        public int OrderId { get; set; }

        [Column("ORDER_NUMBER")]
        [MaxLength(30)]
        public string OrderNumber { get; set; } = string.Empty;

        [Column("BUYER_USER_ID")]
        [MaxLength(450)]
        public string BuyerUserId { get; set; } = string.Empty;

        [Column("PROVIDER_USER_ID")]
        [MaxLength(450)]
        public string ProviderUserId { get; set; } = string.Empty;

        [Column("PROVIDER_ROLE")]
        [MaxLength(50)]
        public string ProviderRole { get; set; } = string.Empty;

        [Column("LISTING_ID")]
        public int ListingId { get; set; }

        [Column("LISTING_TITLE")]
        [MaxLength(200)]
        public string ListingTitle { get; set; } = string.Empty;

        [Column("LISTING_DESCRIPTION")]
        [MaxLength(4000)]
        public string? ListingDescription { get; set; }

        [Column("PRICE_SNAPSHOT", TypeName = "decimal(12,2)")]
        public decimal PriceSnapshot { get; set; }

        [Column("PRICE_UNIT")]
        [MaxLength(30)]
        public string? PriceUnit { get; set; }

        [Column("QUANTITY")]
        public int Quantity { get; set; } = 1;

        [Column("TOTAL_AMOUNT", TypeName = "decimal(12,2)")]
        public decimal TotalAmount { get; set; }

        /// <summary>Merchandise subtotal before tax (marketplace products). Null on legacy / non-taxed orders.</summary>
        [Column("SUBTOTAL_AMOUNT", TypeName = "decimal(12,2)")]
        public decimal? SubtotalAmount { get; set; }

        /// <summary>Tax rate snapshot (e.g. 0.15). Null when tax does not apply.</summary>
        [Column("TAX_RATE", TypeName = "decimal(5,4)")]
        public decimal? TaxRate { get; set; }

        /// <summary>Tax amount included in <see cref="TotalAmount"/>. Null/0 when tax does not apply.</summary>
        [Column("TAX_AMOUNT", TypeName = "decimal(12,2)")]
        public decimal? TaxAmount { get; set; }

        /// <summary>Fixed marketplace platform fee included in <see cref="TotalAmount"/>. Null/0 when not applicable.</summary>
        [Column("PLATFORM_FEE_AMOUNT", TypeName = "decimal(12,2)")]
        public decimal? PlatformFeeAmount { get; set; }

        [Column("STATUS")]
        [MaxLength(30)]
        public string Status { get; set; } = "Pending";

        [Column("PAYMENT_METHOD")]
        [MaxLength(30)]
        public string PaymentMethod { get; set; } = "ManualProof";

        [Column("MENTOR_BOOKING_ID")]
        public int? MentorBookingId { get; set; }

        [Column("CREATED_DATE")]
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [Column("UPDATED_DATE")]
        public DateTime UpdatedDate { get; set; } = DateTime.UtcNow;

        [Column("PAYMENT_STATUS")]
        [MaxLength(30)]
        public string? PaymentStatus { get; set; } = "Pending";

        [Column("FULFILLMENT_STATUS")]
        [MaxLength(30)]
        public string? FulfillmentStatus { get; set; }

        [Column("SHIPPING_ADDRESS")]
        [MaxLength(1000)]
        public string? ShippingAddress { get; set; }

        [Column("COURIER_USER_ID")]
        [MaxLength(450)]
        public string? CourierUserId { get; set; }

        [Column("ORDER_TYPE")]
        [MaxLength(20)]
        public string OrderType { get; set; } = "Listing";

        [Column("NOTES")]
        [MaxLength(2000)]
        public string? Notes { get; set; }

        [Column("IsCancelled")]
        public bool? IsCancelled { get; set; }

        [Column("STRIPE_PAYMENT_INTENT_ID")]
        [MaxLength(100)]
        public string? StripePaymentIntentId { get; set; }

        [Column("STRIPE_CHECKOUT_SESSION_ID")]
        [MaxLength(100)]
        public string? StripeCheckoutSessionId { get; set; }

        [Column("INVOICE_URL")]
        [MaxLength(500)]
        public string? InvoiceUrl { get; set; }

        [Column("INVOICE_NUMBER")]
        [MaxLength(50)]
        public string? InvoiceNumber { get; set; }

        [Column("CANCELLATION_REASON")]
        [MaxLength(2000)]
        public string? CancellationReason { get; set; }

        [Column("CANCELLED_AT")]
        public DateTime? CancelledAt { get; set; }

        [Column("CANCELLED_BY_USER_ID")]
        [MaxLength(450)]
        public string? CancelledByUserId { get; set; }

        [Column("PAYMENT_VERIFICATION_DEADLINE")]
        public DateTime? PaymentVerificationDeadline { get; set; }

        [Column("PAYMENT_REMINDER_SENT_AT")]
        public DateTime? PaymentReminderSentAt { get; set; }

        [Column("LAST_PENDING_REMINDER_AT")]
        public DateTime? LastPendingReminderAt { get; set; }

        [Column("ADMIN_ESCALATION_SENT_AT")]
        public DateTime? AdminEscalationSentAt { get; set; }

        [Column("PAYMENT_VERIFIED_AT")]
        public DateTime? PaymentVerifiedAt { get; set; }

        /// <summary>Vendor/admin marked the shipment as out for delivery.</summary>
        [Column("IS_OUT_FOR_DELIVERY")]
        public bool IsOutForDelivery { get; set; }

        [Column("OUT_FOR_DELIVERY_AT")]
        public DateTime? OutForDeliveryAt { get; set; }

        [Column("OUT_FOR_DELIVERY_BY_USER_ID")]
        [MaxLength(450)]
        public string? OutForDeliveryByUserId { get; set; }

        /// <summary>Buyer confirmed the order was received.</summary>
        [Column("IS_RECEIVED")]
        public bool IsReceived { get; set; }

        [Column("RECEIVED_AT")]
        public DateTime? ReceivedAt { get; set; }

        [Column("RECEIVED_BY_USER_ID")]
        [MaxLength(450)]
        public string? ReceivedByUserId { get; set; }

        /// <summary>Legacy delivered timestamp — kept in sync with <see cref="ReceivedAt"/>.</summary>
        [Column("Deliveredon")]
        public DateTime? DeliveredOn { get; set; }

        /// <summary>When the stock hold for an unpaid product order lapses (cleared once proof is uploaded).</summary>
        [Column("RESERVATION_EXPIRES_AT")]
        public DateTime? ReservationExpiresAt { get; set; }

        /// <summary>Reserved | Committed | Released. Makes approve/reject/expire idempotent.</summary>
        [Column("RESERVATION_STATE")]
        [MaxLength(20)]
        public string? ReservationState { get; set; }

        public ICollection<OrderLineItem> LineItems { get; set; } = new List<OrderLineItem>();
        public ICollection<PaymentProof> PaymentProofs { get; set; } = new List<PaymentProof>();
        public ICollection<OrderAuditLog> AuditLogs { get; set; } = new List<OrderAuditLog>();

        [NotMapped]
        public string PaymentStatusColor
        {
            get
            {
                if (string.Equals(PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(PaymentStatus, "PendingCollection", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(PaymentStatus, "CashOnDelivery", StringComparison.OrdinalIgnoreCase))
                {
                    return "Green";
                }

                if (string.Equals(PaymentStatus, "Rejected", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(PaymentStatus, "Failed", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(PaymentStatus, "Declined", StringComparison.OrdinalIgnoreCase))
                {
                    return "Red";
                }

                if (string.Equals(PaymentStatus, "PendingVerification", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(PaymentStatus, "CheckoutStarted", StringComparison.OrdinalIgnoreCase))
                {
                    return "Yellow";
                }

                var age = DateTime.UtcNow - CreatedDate;
                if (age.TotalDays >= 7)
                {
                    return "Red";
                }
                if (age.TotalDays >= 2)
                {
                    return "Yellow";
                }
                return "Neutral";
            }
        }
    }
}
