/** Aligned with Upstart.Helpers.PasswordPolicy (server is authoritative). */
export const PASSWORD_MIN_LENGTH = 8;
export const PASSWORD_REQUIREMENTS_MESSAGE = "Password must be at least 8 characters.";
export const PASSWORD_MISMATCH_MESSAGE = "Passwords do not match.";

export function isValidPassword(value) {
  return String(value ?? "").length >= PASSWORD_MIN_LENGTH;
}

export function validatePasswordPair(password, confirmPassword) {
  if (!isValidPassword(password))
  {
    return PASSWORD_REQUIREMENTS_MESSAGE;
  }
  if (String(password) !== String(confirmPassword ?? ""))
  {
    return PASSWORD_MISMATCH_MESSAGE;
  }
  return null;
}
