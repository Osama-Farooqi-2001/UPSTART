using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    /// <summary>Lookup list of banks for payout-details dropdown (BANK_MASTER).</summary>
    [Table("BANK_MASTER")]
    public class Bank
    {
        [Key]
        [Column("BANK_ID")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int BankId { get; set; }

        [Required]
        [MaxLength(150)]
        [Column("BANK_NAME", TypeName = "varchar(150)")]
        public string BankName { get; set; } = string.Empty;

        [Column("CREATED_DATE", TypeName = "datetime")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [MaxLength(100)]
        [Column("CREATED_BY", TypeName = "varchar(100)")]
        public string CreatedBy { get; set; } = "System";
    }
}
