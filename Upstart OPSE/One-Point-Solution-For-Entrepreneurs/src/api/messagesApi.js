import API from "./api";
import { normalizeList } from "./apiUtils";

export function mapConversation(dto = {}) {
  return {
    id: dto.id ?? dto.conversationId,
    otherUserId: dto.otherUserId ?? "",
    otherDisplayName: dto.otherDisplayName ?? dto.title ?? "Conversation",
    otherRole: dto.otherRole,
    title: dto.title,
    isPinned: Boolean(dto.isPinned),
    isSupportThread: Boolean(dto.isSupportThread),
    viewedAsSupport: Boolean(dto.viewedAsSupport),
    lastMessageAt: dto.lastMessageAt,
    lastMessagePreview: dto.lastMessagePreview ?? "",
    unreadCount: dto.unreadCount ?? 0,
    hasUnreadOverOneHour: Boolean(dto.hasUnreadOverOneHour),
  };
}

export function mapMessage(dto = {}, viewerId) {
  const senderId = dto.senderUserId ?? dto.senderId;
  const isMine =
    dto.isMine ??
    dto.isFromMe ??
    (viewerId ? senderId === viewerId : undefined);
  return {
    id: dto.id ?? dto.messageId,
    conversationId: dto.conversationId,
    senderUserId: senderId,
    content: dto.content ?? dto.body ?? "",
    createdAt: dto.createdAt ?? dto.sentAt,
    isMine: Boolean(isMine),
    isPinned: Boolean(dto.isPinned),
  };
}

export async function fetchConversations() {
  const response = await API.get("/messages/conversations");
  return normalizeList(response.data?.items ?? response.data).map(mapConversation);
}

export async function fetchConversation(conversationId) {
  const response = await API.get(`/messages/conversations/${conversationId}`);
  const data = response.data ?? {};
  const viewerId = data.viewerId;
  return {
    conversation: mapConversation(data.conversation ?? data),
    messages: normalizeList(data.messages ?? data.items).map((m) => mapMessage(m, viewerId)),
    viewerId,
    coldMessagingRestricted: Boolean(data.coldMessagingRestricted),
    canSendMessage: data.canSendMessage !== false,
    connectionAccepted: Boolean(data.connectionAccepted),
    coldLimitMessage: data.coldLimitMessage ?? "",
  };
}

export async function startConversation({ otherUserId, initialMessage }) {
  const response = await API.post("/messages/conversations", {
    otherUserId,
    initialMessage: initialMessage || undefined,
  });
  const data = response.data ?? {};
  const viewerId = data.viewerId;
  return {
    conversation: mapConversation(data.conversation ?? data),
    messages: normalizeList(data.messages).map((m) => mapMessage(m, viewerId)),
    viewerId,
    coldMessagingRestricted: Boolean(data.coldMessagingRestricted),
    canSendMessage: data.canSendMessage !== false,
    connectionAccepted: Boolean(data.connectionAccepted),
    coldLimitMessage: data.coldLimitMessage ?? "",
  };
}

export async function sendMessage(conversationId, content) {
  const response = await API.post(`/messages/conversations/${conversationId}/messages`, {
    content,
  });
  return mapMessage(response.data?.message ?? response.data);
}

export async function markConversationRead(conversationId) {
  const response = await API.post(`/messages/conversations/${conversationId}/read`);
  return response.data;
}
