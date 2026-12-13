using Upstart.Constants;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Services.Platform;
using Xunit;

namespace Upstart.Tests
{
    public class ProfileRequirementsTests
    {
        private readonly ProfileRequirementsService _sut = new();

        private static ApplicationUser User() => new()
        {
            Id = "u1",
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.com"
        };

        private static UserProfile CompleteDocs(bool withNtn = false) => new()
        {
            UserId = "u1",
            ProfileImageUrl = "/uploads/profiles/x.jpg",
            CnicDocumentUrl = "documents/u1/front.pdf",
            CnicBackDocumentUrl = "documents/u1/back.pdf",
            NtnNumber = withNtn ? "1234567-8" : null,
            Category = "Retail",
            Domain = "Electronics"
        };

        [Theory]
        [InlineData(AppRoles.Admin, true)]
        [InlineData(AppRoles.Mentor, false)]
        [InlineData(AppRoles.Entrepreneur, false)]
        [InlineData(AppRoles.Vendor, false)]
        public void Admin_skips_completion_others_do_not(string role, bool skips)
        {
            Assert.Equal(skips, _sut.SkipsProfileCompletion(role, isSuperAdmin: false));
        }

        [Fact]
        public void SuperAdmin_skips_completion()
        {
            Assert.True(_sut.SkipsProfileCompletion(AppRoles.Mentor, isSuperAdmin: true));
        }

        [Theory]
        [InlineData(AppRoles.Mentor, false)]
        [InlineData(AppRoles.Entrepreneur, false)]
        [InlineData(AppRoles.Vendor, true)]
        [InlineData(AppRoles.Marketing, true)]
        [InlineData(AppRoles.Courier, true)]
        public void Ntn_required_by_role(string role, bool required)
        {
            Assert.Equal(required, _sut.RequiresNtn(role));
        }

        [Fact]
        public void Mentor_incomplete_without_documents()
        {
            var result = _sut.Evaluate(User(), new UserProfile { UserId = "u1" }, AppRoles.Mentor);
            Assert.False(result.ProfileCompleted);
            Assert.Contains("ProfilePicture", result.MissingFields);
            Assert.Contains("CnicFront", result.MissingFields);
            Assert.Contains("CnicBack", result.MissingFields);
            Assert.DoesNotContain("Ntn", result.MissingFields);
        }

        [Fact]
        public void Mentor_complete_with_picture_and_cnic_pdfs()
        {
            var result = _sut.Evaluate(User(), CompleteDocs(), AppRoles.Mentor);
            Assert.True(result.ProfileCompleted);
            Assert.Empty(result.MissingFields);
        }

        [Fact]
        public void Vendor_requires_ntn_and_service_fields()
        {
            var profile = CompleteDocs(withNtn: false);
            profile.Category = null;
            profile.Domain = null;
            var result = _sut.Evaluate(User(), profile, AppRoles.Vendor);
            Assert.False(result.ProfileCompleted);
            Assert.Contains("Ntn", result.MissingFields);
            Assert.Contains("Category", result.MissingFields);
            Assert.Contains("Domain", result.MissingFields);
        }

        [Fact]
        public void Vendor_complete_with_ntn_and_service_fields()
        {
            var result = _sut.Evaluate(User(), CompleteDocs(withNtn: true), AppRoles.Vendor);
            Assert.True(result.ProfileCompleted);
        }

        [Theory]
        [InlineData(AppRoles.Marketing)]
        [InlineData(AppRoles.Courier)]
        public void Marketing_and_courier_skip_cnic_pdfs(string role)
        {
            Assert.True(_sut.UsesPlaceholderCnic(role));
            var profile = new UserProfile
            {
                UserId = "u1",
                ProfileImageUrl = "/uploads/profiles/x.jpg",
                NtnNumber = "1234567-8"
            };
            var result = _sut.Evaluate(User(), profile, role);
            Assert.True(result.ProfileCompleted);
            Assert.DoesNotContain("CnicFront", result.MissingFields);
            Assert.DoesNotContain("CnicBack", result.MissingFields);
            Assert.False(result.RequiresCnicNumber);
            Assert.True(result.UsesPlaceholderCnic);
        }

        [Theory]
        [InlineData(AppRoles.Admin, false)]
        [InlineData(AppRoles.Entrepreneur, false)]
        [InlineData(AppRoles.Mentor, true)]
        [InlineData(AppRoles.Vendor, true)]
        public void Bank_access_by_role(string role, bool allowed)
        {
            Assert.Equal(allowed, _sut.AllowsBankDetails(role));
        }

        [Theory]
        [InlineData("1234567-8", true)]
        [InlineData("12345678", true)]
        [InlineData("1234 567-8", true)]
        [InlineData("123456789", true)]
        [InlineData("1234567890123", true)]
        [InlineData("bad", false)]
        [InlineData("1234567", false)]
        [InlineData("", false)]
        public void Ntn_format(string value, bool expected)
        {
            Assert.Equal(expected, ProfileRequirementsService.IsValidNtn(value));
        }

        [Fact]
        public void Ntn_normalize_eight_digits_adds_hyphen()
        {
            Assert.Equal("1234567-8", ProfileRequirementsService.NormalizeNtn("12345678"));
            Assert.Equal("1234567-8", ProfileRequirementsService.NormalizeNtn("1234567-8"));
            Assert.Equal("123456789", ProfileRequirementsService.NormalizeNtn("123456789"));
        }

        [Theory]
        [InlineData("name@example.com", true)]
        [InlineData("not-an-email", false)]
        [InlineData("", false)]
        public void Email_format(string value, bool expected)
        {
            Assert.Equal(expected, EmailValidator.IsValid(value));
        }

        [Fact]
        public void Password_policy_min_length()
        {
            Assert.False(PasswordPolicy.IsValid("short"));
            Assert.True(PasswordPolicy.IsValid("password1"));
            Assert.Equal(PasswordPolicy.MismatchMessage,
                PasswordPolicy.ValidateNewPassword("password1", "password2")[0]);
        }

        [Fact]
        public void Bank_validator_rejects_admin_style_invalid_iban()
        {
            var errors = BankAccountValidator.Validate("Title", "HBL", "12345678", "INVALID");
            Assert.NotEmpty(errors);
        }

        [Fact]
        public void Bank_validator_accepts_pk_iban()
        {
            var errors = BankAccountValidator.Validate(
                "Ada Lovelace",
                "HBL",
                "123456789012",
                "PK36SCBL0000001123456702");
            Assert.Empty(errors);
        }
    }
}
