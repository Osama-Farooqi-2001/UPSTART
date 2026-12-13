import API from "./api";
import { buildScheduledAt, mapBooking, normalizeList } from "./apiUtils";

export async function fetchMyBookings() {
  const response = await API.get("/bookings/me");
  return normalizeList(response.data).map(mapBooking);
}

/**
 * Bookable slots for a mentor (six 45-min slots/day from 10:00 PKT = UTC+5).
 * Each slot keeps its absolute UTC start so it can be sent back as `scheduledAt`.
 */
export async function fetchMentorAvailability(mentorUserId, date) {
  const response = await API.get(`/bookings/mentors/${mentorUserId}/availability`, {
    params: date ? { date } : {},
  });
  const data = response.data;
  const raw = data?.slots ?? data?.availableSlots ?? data;
  return normalizeList(raw).map((slot) => {
    if (typeof slot === "string") return { time: slot, label: slot, available: true };
    return {
      time: slot.time ?? slot.startTime ?? slot.slot ?? slot.label,
      label: slot.label ?? slot.time ?? slot.startTime ?? slot.slot,
      available: slot.available ?? slot.isAvailable ?? true,
      startUtc: slot.startUtc,
      endUtc: slot.endUtc,
      pktDate: slot.pktDate,
      pktStart: slot.pktStart,
      pktEnd: slot.pktEnd,
    };
  });
}

/**
 * Reserves the slot and creates the IBFT payment order in one call.
 * Resolves to `{ success, booking, checkout, bookingId, orderId }` — use `bookingId` / `orderId`
 * to open the booking checkout (bank instructions + payment proof upload).
 */
export async function createMentorBooking({ mentorUserId, scheduledAt, notes = "" }) {
  const response = await API.post("/bookings/mentor", {
    mentorUserId,
    scheduledAt,
    notes: notes || undefined,
  });
  return response.data;
}

/** Booking + payment order + mentor bank instructions for the checkout / proof-upload page. */
export async function fetchBookingCheckout(bookingId) {
  const response = await API.get(`/bookings/${bookingId}/checkout`);
  return response.data;
}

/** Cancel a pending/confirmed mentor session (entrepreneur or mentor). Releases the slot. */
export async function cancelMentorBooking(bookingId, reason = "") {
  const id = Number(bookingId);
  if (!Number.isFinite(id) || id <= 0) {
    const err = new Error("Booking id is missing. Refresh the page and try again.");
    err.response = { status: 400, data: { message: err.message } };
    throw err;
  }
  const response = await API.post(`/bookings/${id}/cancel`, {
    reason: reason || undefined,
  });
  return response.data;
}

export async function fetchMyWeeklyAvailability() {
  const response = await API.get("/bookings/mentor/availability");
  return response.data;
}

export async function saveMyWeeklyAvailability(days) {
  const response = await API.put("/bookings/mentor/availability", { days });
  return response.data?.item ?? response.data;
}

/** @deprecated — use createMentorBooking */
export async function createBooking(payload) {
  const mentorUserId = payload.mentorUserId ?? payload.mentorId;
  const scheduledAt =
    payload.scheduledAt ??
    buildScheduledAt(payload.date, payload.time);
  return createMentorBooking({
    mentorUserId,
    scheduledAt,
    notes: payload.notes,
  });
}
