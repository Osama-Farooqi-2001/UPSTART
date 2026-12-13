import API from "./api";
import { normalizeList } from "./apiUtils";

export function paymentStatusBadgeClass(color) {
  const key = String(color ?? "Neutral").toLowerCase();
  if (key === "green")
  {
    return "bg-emerald-100 text-emerald-800 border-emerald-200";
  }
  if (key === "yellow")
  {
    return "bg-amber-100 text-amber-900 border-amber-200";
  }
  if (key === "red")
  {
    return "bg-red-100 text-red-800 border-red-200";
  }
  return "bg-slate-100 text-slate-700 border-slate-200";
}

export function mapOrder(dto = {}) {
  return {
    orderId: dto.orderId ?? dto.id,
    orderNumber: dto.orderNumber ?? "",
    listingTitle: dto.listingTitle ?? "",
    totalAmount: dto.totalAmount ?? 0,
    status: dto.status ?? "",
    paymentStatus: dto.paymentStatus ?? "Pending",
    paymentStatusColor: dto.paymentStatusColor ?? "Neutral",
    paymentMethod: dto.paymentMethod ?? "",
    invoiceUrl: dto.invoiceUrl,
    invoiceNumber: dto.invoiceNumber,
    createdDate: dto.createdDate,
    isCancelled: dto.isCancelled ?? false,
    buyerUserId: dto.buyerUserId,
    providerUserId: dto.providerUserId,
    orderType: dto.orderType ?? "Listing",
    mentorBookingId: dto.mentorBookingId ?? null,
    reservationState: dto.reservationState ?? null,
    reservationExpiresAt: dto.reservationExpiresAt ?? null,
    shippingAddress: dto.shippingAddress ?? "",
    lineItems: dto.lineItems ?? [],
    paymentProofs: dto.paymentProofs ?? [],
  };
}

/** Orders whose IBFT proof awaits a decision: the vendor/provider's own, or every order for admins. */
export async function fetchOrdersForPaymentReview() {
  const response = await API.get("/orders/review");
  return normalizeList(response.data?.items ?? response.data).map(mapOrder);
}

/** Vendor/admin decision on an uploaded IBFT proof. Repeating the same decision is a no-op. */
export async function verifyOrderPayment(orderId, { approved, comment } = {}) {
  const response = await API.post(`/orders/${orderId}/verify-payment`, {
    approved: Boolean(approved),
    adminComment: comment || null,
  });
  return mapOrder(response.data?.order ?? response.data);
}

export async function fetchMyOrders() {
  const response = await API.get("/orders/me");
  return normalizeList(response.data?.items ?? response.data).map(mapOrder);
}

/** Orders where the current user is the seller/provider only. */
export async function fetchProviderOrders() {
  const response = await API.get("/orders/provider");
  return normalizeList(response.data?.items ?? response.data).map(mapOrder);
}

export async function createOrder(payload) {
  const response = await API.post("/orders", payload);
  return mapOrder(response.data?.order ?? response.data);
}

export async function cancelOrder(orderId, reason) {
  const response = await API.post(`/orders/${orderId}/cancel`, { reason });
  return response.data;
}

export async function uploadIbftProof(orderId, file) {
  const formData = new FormData();
  formData.append("file", file);
  const response = await API.post(`/orders/${orderId}/ibft-proof`, formData, {
    headers: { "Content-Type": "multipart/form-data" },
  });
  return response.data;
}

export async function downloadOrderInvoice(orderId) {
  const response = await API.get(`/orders/${orderId}/invoice`, {
    responseType: "blob",
  });
  return response.data;
}

export async function createStripeCheckout(orderId, urls = {}) {
  const origin = typeof window !== "undefined" ? window.location.origin : "";
  const response = await API.post(`/orders/${orderId}/stripe-checkout`, {
    successUrl:
      urls.successUrl ||
      `${origin}/dashboard?view=order-details&payment=success&orderId=${encodeURIComponent(orderId)}`,
    cancelUrl:
      urls.cancelUrl ||
      `${origin}/dashboard?view=order-details&payment=cancelled&orderId=${encodeURIComponent(orderId)}`,
  });
  return response.data;
}

export async function confirmStripeCheckout(orderId) {
  const response = await API.post(`/orders/${orderId}/stripe-confirm`);
  return mapOrder(response.data?.order ?? response.data);
}

export async function uploadPaymentProof(orderId, file, { notes, transactionReference } = {}) {
  const formData = new FormData();
  formData.append("file", file);
  if (notes) formData.append("notes", notes);
  if (transactionReference) formData.append("transactionReference", transactionReference);
  const response = await API.post(`/orders/${orderId}/ibft-proof`, formData, {
    headers: { "Content-Type": "multipart/form-data" },
  });
  return response.data;
}

export async function submitOrderPayment(orderId) {
  const response = await API.post(`/orders/${orderId}/submit-payment`);
  return mapOrder(response.data?.order ?? response.data);
}
