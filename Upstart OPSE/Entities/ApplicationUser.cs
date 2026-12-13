using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? MiddleName { get; set; }

    [Required]
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public override string? Email { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(250)]
    public string? Address2 { get; set; }

    [Required]
    [MaxLength(15)]
    [RegularExpression(@"^\d{5}-\d{7}-\d{1}$")]
    public string CNIC { get; set; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; set; }

    [Required]
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    [MaxLength(100)]
    public string? CreatedBy { get; set; }

    public DateTime? ModifiedDate { get; set; }

    [MaxLength(100)]
    public string? ModifiedBy { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Profile / account verification flag — sole source of truth on personal master.</summary>
    public bool IsVerified { get; set; }

    /// <summary>When the profile was verified (SETUP_USERS_PERSONAL_MASTER only).</summary>
    public DateTime? VerifiedDate { get; set; }

    /// <summary>Admin user id who verified the profile (SETUP_USERS_PERSONAL_MASTER only).</summary>
    [MaxLength(450)]
    public string? VerifiedBy { get; set; }

    /// <summary>
    /// Protected flag for the single permanent platform owner.
    /// This user cannot be deleted and has full access across all roles/dashboards.
    /// </summary>
    public bool IsSuperAdmin { get; set; }
}