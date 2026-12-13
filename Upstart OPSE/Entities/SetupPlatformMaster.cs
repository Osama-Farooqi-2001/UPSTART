using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Upstart.Models
{
    /// <summary>
    /// Platform role row. IsVerified / VerifiedDate / VerifiedBy live on SETUP_USERS_PERSONAL_MASTER.
    /// IsRejected (current rejection indicator) lives on this platform row.
    /// </summary>
    [Table("SETUP_PLATFORM_MASTER")]
    public class SetupPlatformMaster
    {
        [Key]
        public string UserId { get; set; } = "";
        public string UserName { get; set; } = "";
        public string RoleId { get; set; } = "";
        public string RoleName { get; set; } = "";

        /// <summary>1 = currently rejected; 0 = not rejected. Must never stay 1 when personal IsVerified = 1.</summary>
        public bool IsRejected { get; set; }

        /// <summary>Optional column; ignored by EF until migration applied.</summary>
        [NotMapped]
        public DateTime? ModifiedDate { get; set; }

        public DateTime CreatedDate { get; set; }
        public string CreatedBy { get; set; } = "";
        public string ConcurrencyStamp { get; set; } = "";
    }
}
