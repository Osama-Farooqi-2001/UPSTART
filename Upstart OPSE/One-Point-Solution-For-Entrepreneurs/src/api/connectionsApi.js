import API from "./api";
import { normalizeApiRole, normalizeList } from "./apiUtils";

export const CONNECTION_STATUS = {
  NONE: "None",
  PENDING_OUTGOING: "PendingOutgoing",
  PENDING_INCOMING: "PendingIncoming",
  CONNECTED: "Connected",
  DECLINED: "Declined",
  CANCELLED: "Cancelled",
};

export function mapConnectionRequestItem(dto = {}) {
  return {
    connectionId: dto.connectionId ?? dto.ConnectionId ?? dto.id ?? dto.Id ?? null,
    userId: dto.userId ?? dto.UserId,
    fullName: dto.fullName ?? dto.FullName ?? dto.displayName ?? "User",
    role: normalizeApiRole(dto.role ?? dto.Role) || dto.role,
    profilePicture: dto.profilePicture ?? dto.ProfilePicture ?? dto.profileImageUrl,
    introMessage: dto.introMessage ?? dto.IntroMessage ?? "",
    createdAt: dto.createdAt ?? dto.CreatedAt,
    status: dto.status ?? dto.Status ?? "Pending",
  };
}

export async function sendConnectionRequest({
  targetUserId,
  introMessage = "",
  unverifiedRiskAcknowledged = false,
} = {}) {
  const response = await API.post("/connections", {
    targetUserId,
    introMessage: introMessage || undefined,
    unverifiedRiskAcknowledged: Boolean(unverifiedRiskAcknowledged),
  });
  return response.data;
}

export async function fetchIncomingConnectionRequests() {
  const response = await API.get("/connections/incoming");
  return normalizeList(response.data).map(mapConnectionRequestItem);
}

export async function fetchOutgoingConnectionRequests() {
  const response = await API.get("/connections/outgoing");
  return normalizeList(response.data).map(mapConnectionRequestItem);
}

export async function fetchMyConnections() {
  const response = await API.get("/connections/me");
  return normalizeList(response.data).map(mapConnectionRequestItem);
}

export async function fetchConnectionStatus(otherUserId) {
  const response = await API.get(`/connections/status/${otherUserId}`);
  const data = response.data ?? {};
  return {
    otherUserId: data.otherUserId ?? otherUserId,
    connectionStatus: data.connectionStatus ?? CONNECTION_STATUS.NONE,
    connectionId: data.connectionId ?? null,
  };
}

export async function acceptConnectionRequest(connectionId) {
  const response = await API.post(`/connections/${connectionId}/accept`);
  return response.data;
}

export async function declineConnectionRequest(connectionId) {
  const response = await API.post(`/connections/${connectionId}/decline`);
  return response.data;
}

export async function cancelConnectionRequest(connectionId) {
  const id = Number(connectionId);
  if (!Number.isFinite(id) || id <= 0) {
    const err = new Error("Connection request id is missing. Refresh the page and try again.");
    err.response = { status: 400, data: { message: err.message } };
    throw err;
  }
  const response = await API.post(`/connections/${id}/cancel`);
  return response.data;
}

export async function fetchInteractionSafety(targetUserId) {
  const response = await API.get(`/verification/safety/${targetUserId}`);
  return response.data ?? { allowed: true };
}
