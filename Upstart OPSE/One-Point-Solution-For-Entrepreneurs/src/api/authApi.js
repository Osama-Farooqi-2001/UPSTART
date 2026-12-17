import API from "./api";
import { getSignupRoles, normalizeRoles } from "./roleUtils";

const ROLE_ENDPOINTS = ["/roles", "/auth/roles"];

/** Extract a readable message from ASP.NET error responses. */
export function getApiErrorMessage(err, fallback = "Request failed.") {
  const data = err?.response?.data;
  if (!data)
  {
    return err?.message || fallback;
  }
  if (typeof data === "string")
  {
    return data;
  }

  if (data.errors && typeof data.errors === "object") {
    const messages = Object.entries(data.errors).flatMap(([field, msgs]) => {
      const list = Array.isArray(msgs) ? msgs : [msgs];
      return list.filter(Boolean).map((msg) => `${field}: ${msg}`);
    });
    if (messages.length > 0)
    {
      return messages.join(" ");
    }
  }

  if (data.message)
  {
    return data.message;
  }
  if (data.title && data.title !== "One or more validation errors occurred.")
  {
    return data.title;
  }
  if (data.title)
  {
    return data.title;
  }
  return fallback;
}

/** Prefer C# `alert` / `message` fields from successful API responses. */
export function getApiSuccessMessage(data, fallback = "Done.") {
  if (!data)
  {
    return fallback;
  }
  if (typeof data === "string" && data.trim())
  {
    return data.trim();
  }
  const msg = data.alert ?? data.message;
  if (typeof msg === "string" && msg.trim())
  {
    return msg.trim();
  }
  return fallback;
}

/** Show a browser alert using the message returned by the C# API. */
export function showApiAlert(data, fallback = "Done.") {
  const msg = getApiSuccessMessage(data, fallback);
  if (typeof window !== "undefined" && typeof window.alert === "function") {
    window.alert(msg);
  }
  return msg;
}

export async function fetchSignupRoles() {
  let lastError = null;

  for (const path of ROLE_ENDPOINTS) {
    try {
      const response = await API.get(path);
      const roles = getSignupRoles(response.data);

      if (roles.length > 0) {
        return roles;
      }

      console.warn(`No signup roles returned from ${path}`, response.data);
    } catch (err) {
      lastError = err;
      console.warn(`Failed to fetch roles from ${path}:`, err?.message ?? err);
    }
  }

  throw lastError ?? new Error("Unable to load roles from the server.");
}

export async function registerUser(payload) {
  const response = await API.post("/auth/register", payload);
  return response.data;
}

/** Completes signup after OTP verification and returns auth tokens. */
export async function verifySignupOtp({ email, otp, sessionId }) {
  const body = {
    email: email.trim(),
    otp: String(otp).trim(),
  };
  if (sessionId)
  {
    body.sessionId = sessionId;
  }

  const response = await API.post("/auth/signup/verify", body);
  return response.data;
}

export async function loginUser(credentials) {
  const response = await API.post("/auth/login", credentials);
  return response.data;
}

export async function fetchCurrentUser() {
  const response = await API.get("/roles/me");
  return response.data;
}

/** Step 1 — email a 6-digit password-reset OTP. */
export async function requestPasswordReset(email) {
  const response = await API.post(
    "/auth/forgot-password",
    { email: email.trim() },
    { timeout: 25000 }
  );
  return response.data;
}

/** Signup or password-reset OTP verification. */
export async function verifyOtp({ email, otp, purpose = "signup", sessionId }) {
  const isReset =
    purpose === "reset-password" ||
    purpose === "ForgotPassword" ||
    purpose === "PasswordReset" ||
    purpose === "forgotpassword" ||
    purpose === "passwordreset";

  if (isReset) {
    const body = {
      email: email.trim(),
      otp: String(otp).trim(),
      purpose: "reset-password",
    };
    if (sessionId)
    {
      body.sessionId = sessionId;
    }
    const response = await API.post("/auth/password/verify-otp", body);
    return response.data;
  }

  return verifySignupOtp({ email, otp, sessionId });
}

/** Resend signup OTP or password-reset OTP. */
export async function resendOtp({ email, purpose = "signup", sessionId }) {
  const response = await API.post("/auth/resend-otp", {
    email: email.trim(),
    purpose,
    sessionId,
  });
  return response.data;
}

/**
 * Step 3 — set a new password after OTP verification.
 * Body matches POST /api/auth/reset-password
 */
export async function resetPassword({
  email,
  sessionId,
  newPassword,
  confirmPassword,
}) {
  const response = await API.post("/auth/reset-password", {
    email: String(email || "").trim(),
    sessionId: String(sessionId || "").trim(),
    newPassword,
    confirmPassword: confirmPassword ?? newPassword,
  });
  return response.data;
}

/**
 * Change password while already using a permanent password.
 * Requires currentPassword. Do NOT use for first-login temp-password setup.
 */
export async function changePassword({ currentPassword, newPassword, confirmPassword }) {
  const response = await API.post("/auth/change-password", {
    currentPassword,
    newPassword,
    confirmPassword: confirmPassword ?? newPassword,
  });
  return response.data;
}

/**
 * First login after admin-created temp password.
 * JWT from temp login is required. Body is new + confirm only — no currentPassword.
 */
export async function setupPassword({ newPassword, confirmPassword }) {
  const response = await API.post("/auth/setup-password", {
    newPassword,
    confirmPassword: confirmPassword ?? newPassword,
  });
  return response.data;
}

export function extractResetToken(data, fallbackOtp = "") {
  return (
    data?.token ??
    data?.resetToken ??
    data?.passwordResetToken ??
    data?.Token ??
    fallbackOtp
  );
}

export { normalizeRoles, getSignupRoles };
