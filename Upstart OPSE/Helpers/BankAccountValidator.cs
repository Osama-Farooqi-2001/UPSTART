using System.Text.RegularExpressions;

namespace Upstart.Helpers
{
    public static class BankAccountValidator
    {
        // Pakistan IBAN: PK + 2 check digits + 20 alphanumeric (total 24).
        private static readonly Regex IbanRegex = new(@"^PK\d{2}[A-Z0-9]{20}$",RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex AccountNumberRegex = new(@"^[0-9]{8,24}$",RegexOptions.Compiled);

        public static IReadOnlyList<string> Validate(string? accountTitle,string? bankName,string? accountNumber,string? iban)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(accountTitle))
            {
                errors.Add("Account title is required.");
            }
            else if (accountTitle.Trim().Length > 200)
            {
                errors.Add("Account title must be 200 characters or fewer.");
            }

            if (string.IsNullOrWhiteSpace(bankName))
            {
                errors.Add("Bank name is required.");
            }
            else if (bankName.Trim().Length > 150)
            {
                errors.Add("Bank name must be 150 characters or fewer.");
            }

            var acct = (accountNumber ?? string.Empty).Trim().Replace(" ", "");
            if (acct.Length == 0)
            {
                errors.Add("Account number is required.");
            }
            else if (!AccountNumberRegex.IsMatch(acct))
            {
                errors.Add("Account number must be 8–24 digits.");
            }

            var ibanNorm = NormalizeIban(iban);
            if (ibanNorm.Length == 0)
            {
                errors.Add("IBAN is required.");
            }
            else if (!IbanRegex.IsMatch(ibanNorm))
            {
                errors.Add("IBAN must be a valid Pakistani IBAN (e.g. PK00XXXX…).");
            }

            return errors;
        }

        public static void EnsureValid(string? accountTitle,string? bankName,string? accountNumber,string? iban)
        {
            var errors = Validate(accountTitle, bankName, accountNumber, iban);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException(errors[0]);
            }
        }

        public static string NormalizeIban(string? iban) => (iban ?? string.Empty).Trim().Replace(" ", "").ToUpperInvariant();

        public static string NormalizeAccountNumber(string? accountNumber) => (accountNumber ?? string.Empty).Trim().Replace(" ", "");
    }
}
