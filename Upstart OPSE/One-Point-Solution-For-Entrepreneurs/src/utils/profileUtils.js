/** Admin-approved verification (from API isVerified or status). */
export function isUserVerified(user) {
  if (!user)
  {
    return false;
  }
  if (user.isVerified === true)
  {
    return true;
  }
  const status = String(user.verificationStatus ?? user.status ?? "").toLowerCase();
  return status === "verified" || status === "approved";
}

function resolveApiHost() {
  if (import.meta.env.VITE_API_URL) {
    return String(import.meta.env.VITE_API_URL).replace(/\/$/, "");
  }
  // Same-origin (Vercel /api + /uploads rewrites) when VITE_API_URL is unset.
  if (typeof window !== "undefined" && window.location?.origin) {
    return window.location.origin.replace(/\/$/, "");
  }
  return "";
}

/** Turn relative API media paths into absolute URLs when needed. */
export function resolveMediaUrl(url) {
  if (!url || typeof url !== "string") {
    return null;
  }
  const trimmed = url.trim();
  if (/^https?:\/\//i.test(trimmed) || trimmed.startsWith("data:") || trimmed.startsWith("blob:")) {
    return trimmed;
  }
  const apiHost = resolveApiHost();
  if (trimmed.startsWith("/") && apiHost) return `${apiHost}${trimmed}`;
  return trimmed;
}

/** Short display for GUID user ids (read-only in profile). */
export function formatUserId(userId) {
  if (!userId)
  {
    return "—";
  }
  const s = String(userId);
  if (s.length <= 12)
  {
    return s;
  }
  return `${s.slice(0, 8)}…${s.slice(-4)}`;
}

export function mapMyProfile(dto = {}) {
  const userId = dto.userId ?? dto.id;
  const firstName = dto.firstName ?? dto.first_name ?? "";
  const lastName = dto.lastName ?? dto.last_name ?? "";
  const fullName = [firstName, lastName].filter(Boolean).join(" ").trim();
  const username = dto.userName ?? dto.username ?? "";
  const displayName =
    dto.displayName ?? (fullName || username || "User");

  return {
    ...dto,
    userId,
    id: userId,
    firstName,
    lastName,
    email: dto.email ?? "",
    username,
    displayName,
    phone: dto.phone ?? dto.phoneNumber ?? "",
    bio: dto.bio ?? dto.about ?? "",
    headline: dto.headline ?? dto.tagline ?? "",
    profileImageUrl:
      dto.profileImageUrl ?? dto.avatarUrl ?? dto.profilePictureUrl ?? null,
    isVerified: isUserVerified(dto),
    verificationStatus: dto.verificationStatus,
    isProfileComplete: dto.isProfileComplete,
    ntnNumber: dto.ntnNumber ?? "",
    ntnLocked: Boolean(dto.ntnLocked || dto.ntnNumber),
  };
}

/** Pakistani NTN: 1234567-8, 9 digits, or 13 digits. */
export const NTN_FORMAT_MESSAGE =
  "NTN must be 7 digits with a check digit (e.g. 1234567-8), 9 digits, or 13 digits.";

export const NTN_LOCKED_MESSAGE =
  "NTN cannot be changed once saved. A different NTN requires a new vendor account.";

export function normalizeNtn(value) {
  const raw = String(value ?? "").trim().replace(/\s+/g, "");
  if (!raw) return "";
  const digits = raw.replace(/\D/g, "");
  if (digits.length === 8) {
    return `${digits.slice(0, 7)}-${digits.slice(7)}`;
  }
  if (digits.length === 9 || digits.length === 13) {
    return digits;
  }
  return raw;
}

export function isValidNtn(value) {
  const normalized = normalizeNtn(value);
  return /^(\d{7}-\d{1}|\d{9}|\d{13})$/.test(normalized);
}

export function buildProfileUpdatePayload(form, { ntnLocked = false } = {}) {
  const firstName = form.firstName?.trim() ?? "";
  const lastName = form.lastName?.trim() ?? "";
  const displayName = [firstName, lastName].filter(Boolean).join(" ").trim();

  const payload = {
    firstName,
    lastName,
    email: form.email?.trim(),
    phone: form.phone?.trim(),
    userName: form.username?.trim() || undefined,
    displayName: displayName || undefined,
    bio: form.bio?.trim(),
    headline: form.headline?.trim(),
    tagline: form.headline?.trim(),
    domain: form.domain?.trim(),
    category: form.category?.trim(),
    about: form.bio?.trim(),
  };

  // Do not resubmit NTN once locked — backend also rejects changes.
  if (!ntnLocked && form.ntnNumber != null) {
    payload.ntnNumber = normalizeNtn(form.ntnNumber) || form.ntnNumber?.trim();
  }

  return payload;
}
