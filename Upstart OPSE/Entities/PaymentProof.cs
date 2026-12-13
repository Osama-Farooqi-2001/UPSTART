using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("PAYMENT_PROOF_MASTER")]
    public class PaymentProof
    {
        [Key]
        [Column("PAYMENT_PROOF_ID")]
        public int PaymentProofId { get; set; }

        [Column("ORDER_ID")]
        public int OrderId { get; set; }

        [Column("UPLOADED_BY_USER_ID")]
        [MaxLength(450)]
        public string UploadedByUserId { get; set; } = string.Empty;

        [Column("FILE_URL")]
        [MaxLength(500)]
        public string FileUrl { get; set; } = string.Empty;

        [Column("NOTES")]
        [MaxLength(2000)]
        public string? Notes { get; set; }

        [Column("ADMIN_COMMENT")]
        [MaxLength(2000)]
        public string? AdminComment { get; set; }

        [Column("UPLOADED_DATE")]
        public DateTime UploadedDate { get; set; } = DateTime.UtcNow;

        [Column("STATUS")]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        [Column("REVIEWED_BY_USER_ID")]
        [MaxLength(450)]
        public string? ReviewedByUserId { get; set; }

        [Column("REVIEWED_DATE")]
        public DateTime? ReviewedDate { get; set; }

        [Column("TRANSACTION_REFERENCE")]
        [MaxLength(100)]
        public string? TransactionReference { get; set; }

        [Column("AMOUNT", TypeName = "decimal(12,2)")]
        public decimal? Amount { get; set; }

        [Column("CONTENT_TYPE")]
        [MaxLength(100)]
        public string? ContentType { get; set; }

        [Column("ORIGINAL_FILE_NAME")]
        [MaxLength(260)]
        public string? OriginalFileName { get; set; }

        [ForeignKey(nameof(OrderId))]
        public PlatformOrder? Order { get; set; }
    }
}
