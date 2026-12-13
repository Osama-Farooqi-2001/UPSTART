using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Entities
{
    [Table("STOCK_ALERT_STATE")]
    public class StockAlertState
    {
        [Key]
        [Column("PRODUCT_ID")]
        public int ProductId { get; set; }

        [Column("LAST_ALERT_AT")]
        public DateTime? LastAlertAt { get; set; }

        [Column("ALERT_ACTIVE")]
        public bool AlertActive { get; set; }
    }
}
