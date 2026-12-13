import API from "./api";
import { normalizeList, roleToApiRole } from "./apiUtils";

export async function fetchNotifications(unreadOnly = false) {
  const response = await API.get("/notifications", {
    params: unreadOnly ? { unreadOnly: true } : {},
  });
  return normalizeList(response.data);
}

export async function fetchNotification(id) {
  const response = await API.get(`/notifications/${id}`);
  return response.data;
}

export async function markNotificationRead(id) {
  try {
    const response = await API.post(`/notifications/${id}/read`);
    return response.data;
  } catch {
    const response = await API.patch(`/notifications/${id}/read`);
    return response.data;
  }
}

export async function fetchUnreadCount() {
  const response = await API.get("/notifications/unread-count");
  const data = response.data;
  if (typeof data === "number")
  {
    return data;
  }
  return data?.count ?? data?.unreadCount ?? 0;
}

/** Admin broadcast — all users, one role, or one user */
export async function broadcastNotification({ title, message, targetRole, targetUserId }) {
  const body = { title, message };
  if (targetUserId) {
    body.targetUserId = targetUserId;
  } else if (targetRole) {
    body.targetRole = roleToApiRole(targetRole);
  }
  const response = await API.post("/notifications/broadcast", body);
  return response.data;
}

/** @deprecated use broadcastNotification */
export async function sendNotification(payload) {
  const { title, message, audience, roles, userIds, targetRole, targetUserId } = payload;
  if (targetUserId || (audience === "users" && userIds?.[0])) {
    return broadcastNotification({
      title,
      message,
      targetUserId: targetUserId ?? userIds[0],
    });
  }
  if (audience === "role" && (roles?.[0] || targetRole)) {
    return broadcastNotification({
      title,
      message,
      targetRole: roles?.[0] ?? targetRole,
    });
  }
  return broadcastNotification({ title, message });
}

export async function sendWelcomeProfileNotification(userId) {
  try {
    const response = await API.post("/notifications/welcome-profile", { userId });
    return response.data;
  } catch {
    return null;
  }
}
