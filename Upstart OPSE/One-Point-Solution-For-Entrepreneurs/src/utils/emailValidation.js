/** Aligned with Upstart.Helpers.EmailValidator / SP email checks. */
export const EMAIL_PATTERN =
  /^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)+$/i;

export const EMAIL_ERROR =
  "Please enter a valid email address (example: name@example.com).";

export function isValidEmail(value) {
  const email = String(value ?? "").trim();
  if (email.length < 6 || email.length > 256)
  {
    return false;
  }
  if (email.includes(" ") || email.includes("..") || email.includes("@@"))
  {
    return false;
  }
  if (!EMAIL_PATTERN.test(email))
  {
    return false;
  }
  const at = email.indexOf("@");
  if (at <= 0 || at !== email.lastIndexOf("@"))
  {
    return false;
  }
  const host = email.slice(at + 1);
  return host.includes(".") && !host.startsWith(".") && !host.endsWith(".");
}

/** Default OTP lifetime used when the API does not return expiresAtUtc. */
export const OTP_EXPIRY_MINUTES = 10;
export const OTP_EXPIRY_SECONDS = OTP_EXPIRY_MINUTES * 60;

export function resolveOtpExpirySeconds(apiPayload = {}) {
  const minutes = Number(apiPayload.expiresInMinutes);
  if (Number.isFinite(minutes) && minutes > 0) {
    return Math.round(minutes * 60);
  }
  return OTP_EXPIRY_SECONDS;
}

export function secondsUntilUtc(expiresAtUtc) {
  if (!expiresAtUtc)
  {
    return null;
  }
  const end = new Date(expiresAtUtc).getTime();
  if (Number.isNaN(end))
  {
    return null;
  }
  return Math.max(0, Math.floor((end - Date.now()) / 1000));
}

export function formatMmSs(totalSeconds) {
  const s = Math.max(0, Math.floor(totalSeconds));
  const m = Math.floor(s / 60);
  const r = s % 60;
  return `${String(m).padStart(2, "0")}:${String(r).padStart(2, "0")}`;
}
