using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    /// <summary>
    /// Provider payout bank details — maps to PROVIDER_PAYMENT_DETAILS.
    /// Form fields only: Account title, Bank name, Account number, IBAN.
    /// </summary>
    [Table("PROVIDER_PAYMENT_DETAILS")]
    public class ProviderPaymentDetails
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Required, MaxLength(450)]
        [Column("USER_ID")]
        public string UserId { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        [Column("ACCOUNT_TITLE")]
        public string AccountTitle { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        [Column("BANK_NAME")]
        public string BankName { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        [Column("ACCOUNT_NUMBER")]
        public string AccountNumber { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        [Column("IBAN")]
        public string Iban { get; set; } = string.Empty;

        [Column("UPDATED_AT")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [Column("IS_LOCKED")]
        public bool IsLocked { get; set; }

        [Column("LOCKED_AT")]
        public DateTime? LockedAt { get; set; }
    }
}
