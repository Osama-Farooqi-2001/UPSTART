import API from "./api";
import { normalizeList } from "./apiUtils";

export function mapInquiryItem(dto = {}) {
  return {
    inquiryId: dto.inquiryId ?? dto.id,
    subject: dto.subject ?? "",
    category: dto.category ?? "General",
    status: dto.status ?? "Open",
    createdAt: dto.createdAt,
    fromUserId: dto.fromUserId,
    fromName: dto.fromName ?? "User",
    fromEmail: dto.fromEmail ?? null,
    toUserId: dto.toUserId ?? null,
    toName: dto.toName ?? null,
    preview: dto.preview ?? "",
    replyCount: dto.replyCount ?? 0,
    message: dto.message ?? "",
    replies: Array.isArray(dto.replies)
      ? dto.replies.map((r) => ({
          replyId: r.replyId ?? r.id,
          fromUserId: r.fromUserId,
          fromName: r.fromName ?? "User",
          message: r.message ?? "",
          createdAt: r.createdAt,
        }))
      : [],
  };
}

export async function createInquiry(payload) {
  const response = await API.post("/inquiries", payload);
  return mapInquiryItem(response.data?.inquiry ?? response.data?.item ?? response.data);
}

export async function requestQuote({ toUserId, subject, message, category = "BulkQuote" } = {}) {
  const response = await API.post("/inquiries/quote", {
    toUserId,
    subject,
    message,
    category,
  });
  return mapInquiryItem(response.data?.inquiry ?? response.data?.item ?? response.data);
}

export async function fetchMyInquiries() {
  const response = await API.get("/inquiries/mine");
  return normalizeList(response.data).map(mapInquiryItem);
}

export async function fetchInquiryInbox() {
  const response = await API.get("/inquiries/inbox");
  return normalizeList(response.data).map(mapInquiryItem);
}

export async function fetchInquiryDetail(inquiryId) {
  const response = await API.get(`/inquiries/${inquiryId}`);
  return mapInquiryItem(response.data?.inquiry ?? response.data?.item ?? response.data);
}

export async function replyToInquiry(inquiryId, message) {
  const response = await API.post(`/inquiries/${inquiryId}/reply`, { message });
  return mapInquiryItem(response.data?.inquiry ?? response.data?.item ?? response.data);
}
