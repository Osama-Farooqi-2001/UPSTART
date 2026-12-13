import API from "./api";
import { mapVerificationItem, normalizeList } from "./apiUtils";

export async function fetchPendingVerifications() {
  const response = await API.get("/admin/verifications/pending");
  return normalizeList(response.data).map(mapVerificationItem);
}

export async function fetchAllVerifications() {
  const response = await API.get("/admin/verifications/all");
  return normalizeList(response.data).map(mapVerificationItem);
}

export async function fetchNonVerifiedUsers() {
  const response = await API.get("/admin/verifications/non-verified");
  return normalizeList(response.data).map(mapVerificationItem);
}

export async function approveVerification(userId, notes = "") {
  const response = await API.post("/admin/verifications/approve", {
    userId,
    notes: notes || undefined,
  });
  return response.data;
}

export async function rejectVerification(userId, reason = "") {
  const response = await API.post("/admin/verifications/reject", {
    userId,
    reason,
  });
  return response.data;
}
