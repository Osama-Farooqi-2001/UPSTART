import API from "./api";
import { mapAdminUser, normalizeList } from "./apiUtils";
import { resolveMediaUrl } from "../utils/profileUtils";

export async function fetchAdminUsers(params = {}) {
  const response = await API.get("/admin/users", { params });
  return normalizeList(response.data).map(mapAdminUser);
}

export async function fetchAdminUserProfile(userId) {
  const response = await API.get(`/admin/users/${userId}/profile`);
  return response.data;
}

/** Open a private CNIC/document URL using the admin JWT (blob download). */
export async function openProtectedDocument(url) {
  if (!url || typeof url !== "string") {
    throw new Error("Document is not available.");
  }

  const trimmed = url.trim();
  const isPublicUpload =
    trimmed.includes("/uploads/") ||
    trimmed.startsWith("uploads/");
  const isAbsolutePublic =
    /^https?:\/\//i.test(trimmed) && !trimmed.includes("/api/");

  if (isPublicUpload || isAbsolutePublic) {
    const href = resolveMediaUrl(
      trimmed.startsWith("uploads/") ? `/${trimmed}` : trimmed
    );
    window.open(href, "_blank", "noopener,noreferrer");
    return;
  }

  // Axios baseURL already includes /api — strip a leading /api if present.
  let path = trimmed;
  if (path.startsWith("/api/")) {
    path = path.slice(4);
  } else if (path.startsWith("api/")) {
    path = `/${path.slice(3)}`;
  }
  if (!path.startsWith("/")) {
    path = `/${path}`;
  }

  const response = await API.get(path, { responseType: "blob" });
  const contentType = response.headers?.["content-type"] || "";
  if (contentType.includes("application/json")) {
    const text = await response.data.text();
    let message = "Unable to open document.";
    try {
      message = JSON.parse(text)?.message || message;
    } catch {
      /* ignore */
    }
    throw new Error(message);
  }

  const blobUrl = URL.createObjectURL(response.data);
  window.open(blobUrl, "_blank", "noopener,noreferrer");
  // Revoke later so the new tab has time to load.
  window.setTimeout(() => URL.revokeObjectURL(blobUrl), 60_000);
}

export async function updateAdminUserProfile(userId, payload) {
  const response = await API.put(`/admin/users/${userId}/profile`, payload);
  return response.data;
}

/** Admin creates a user — backend emails welcome + username + password. */
export async function createAdminUser(payload) {
  const response = await API.post("/admin/users", payload);
  return response.data;
}

export async function fetchUserReport(fromDate, toDate) {
  const response = await API.get("/admin/reports/users", {
    params: { fromDate, toDate },
  });
  return response.data;
}

export async function fetchBookingReport(fromDate, toDate) {
  const response = await API.get("/admin/reports/bookings", {
    params: { fromDate, toDate },
  });
  return response.data;
}
