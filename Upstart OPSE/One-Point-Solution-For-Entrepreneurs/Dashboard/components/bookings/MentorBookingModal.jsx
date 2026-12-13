import React, { useEffect, useMemo, useState } from "react";
import { createMentorBooking, fetchMentorAvailability } from "../../../src/api/bookingsApi";
import { getApiErrorMessage } from "../../../src/api/authApi";
import { VIEW_KEYS } from "../../constants/views";

const PKT_OFFSET_HOURS = 5;

const SLOT_TAKEN_MESSAGE =
  "This time slot has already been booked. Please select another available time.";

const localTime = (iso) =>
  new Date(iso).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });

function pktDateLabel(pktDate) {
  const [y, m, d] = pktDate.split("-").map(Number);
  return new Date(Date.UTC(y, m - 1, d)).toLocaleDateString([], {
    weekday: "short",
    day: "numeric",
    month: "short",
    year: "numeric",
    timeZone: "UTC",
  });
}

export default function MentorBookingModal({ mentor, onClose, onSuccess, navigateToView }) {
  const [slots, setSlots] = useState([]);
  const [slotsLoading, setSlotsLoading] = useState(true);
  const [date, setDate] = useState("");
  const [selectedStart, setSelectedStart] = useState("");
  const [notes, setNotes] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  const mentorId = mentor?.id ?? mentor?.userId;

  const loadSlots = React.useCallback(async () => {
    if (!mentorId) return;
    setSlotsLoading(true);
    setError("");
    try {
      const loaded = await fetchMentorAvailability(mentorId);
      setSlots(loaded.filter((s) => s.startUtc && s.pktDate));
    } catch (err) {
      setSlots([]);
      setError(getApiErrorMessage(err, "Unable to load mentor availability. Please try again."));
    } finally {
      setSlotsLoading(false);
    }
  }, [mentorId]);

  useEffect(() => {
    loadSlots();
  }, [loadSlots]);

  const days = useMemo(() => {
    const map = new Map();
    slots.forEach((slot) => {
      if (!map.has(slot.pktDate)) map.set(slot.pktDate, []);
      map.get(slot.pktDate).push(slot);
    });
    return [...map.entries()]
      .map(([pktDate, daySlots]) => ({
        pktDate,
        slots: daySlots,
        hasAvailable: daySlots.some((s) => s.available),
      }))
      .filter((day) => day.hasAvailable);
  }, [slots]);

  // Default to the first day that still has an open slot.
  useEffect(() => {
    if (days.length > 0 && !days.some((d) => d.pktDate === date)) {
      setDate(days[0].pktDate);
      setSelectedStart("");
    }
  }, [days, date]);

  if (!mentor) {
    return null;
  }

  const daySlots = days.find((d) => d.pktDate === date)?.slots ?? [];
  const localDiffersFromPkt =
    daySlots.length > 0 && localTime(daySlots[0].startUtc) !== daySlots[0].pktStart &&
    new Date().getTimezoneOffset() !== -PKT_OFFSET_HOURS * 60;
  const localZone = Intl.DateTimeFormat().resolvedOptions().timeZone;

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    if (!selectedStart) {
      setError("Please select a time slot.");
      return;
    }
    setLoading(true);
    try {
      const result = await createMentorBooking({
        mentorUserId: mentorId,
        scheduledAt: selectedStart, // absolute UTC instant of the PKT slot
        notes,
      });
      onSuccess?.(result);
      onClose();

      // Slot is now reserved; continue to the IBFT checkout (bank details + payment proof upload).
      const bookingId = result?.bookingId ?? result?.checkout?.bookingId;
      const orderId = result?.orderId ?? result?.checkout?.orderId ?? null;
      if (navigateToView && bookingId) {
        navigateToView(VIEW_KEYS.BOOKING_CHECKOUT, { bookingId, orderId });
      }
    } catch (err) {
      const status = err?.response?.status;
      const data = err?.response?.data ?? {};
      const code = data.code ?? data.reasonCode;
      if (status === 409 || code === "SLOT_TAKEN") {
        setError(SLOT_TAKEN_MESSAGE);
        setSelectedStart("");
        loadSlots();
      } else if (
        code === "NOT_VERIFIED" ||
        code === "MENTOR_NOT_VERIFIED" ||
        data.allowed === false ||
        String(data.verificationStatus ?? "").toLowerCase() === "pending"
      ) {
        setError(
          data.message ||
            "This mentor is not verified yet. Please choose a verified mentor or try again later."
        );
      } else if (status === 403) {
        setError(
          data.message ||
            "Only entrepreneurs can book mentor sessions. Finish signup as an entrepreneur to continue."
        );
      } else {
        setError(getApiErrorMessage(err, "Unable to book session."));
      }
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/50 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl max-w-md w-full max-h-[90vh] overflow-y-auto">
        <div className="px-6 py-5 border-b border-slate-100 flex justify-between items-center">
          <h2 className="text-lg font-bold text-slate-900">Book 1-on-1 Session</h2>
          <button type="button" onClick={onClose} className="text-slate-500 hover:text-slate-800">✕</button>
        </div>
        <form onSubmit={handleSubmit} className="px-6 py-5 space-y-4">
          <p className="text-sm text-slate-600">
            with <span className="font-semibold text-slate-900">{mentor.displayName ?? mentor.username}</span>
          </p>

          {slotsLoading ? (
            <p className="text-sm text-slate-500">Loading available slots...</p>
          ) : days.length === 0 ? (
            <div className="space-y-2">
              <p className="text-sm text-slate-500">
                No open slots in the next two weeks for this mentor.
              </p>
              <button
                type="button"
                onClick={loadSlots}
                className="text-sm font-semibold text-blue-700 underline"
              >
                Retry loading availability
              </button>
            </div>
          ) : (
            <>
              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">Date (Pakistan time)</label>
                <select
                  value={date}
                  onChange={(e) => {
                    setDate(e.target.value);
                    setSelectedStart("");
                  }}
                  className="w-full px-4 py-2 border border-slate-300 rounded-xl focus:ring-2 focus:ring-blue-500 outline-none"
                >
                  {days.map((day) => (
                    <option key={day.pktDate} value={day.pktDate}>{pktDateLabel(day.pktDate)}</option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">
                  Time slot <span className="text-slate-400 font-normal">(45 min, PKT = UTC+5)</span>
                </label>
                <div className="grid grid-cols-2 gap-2">
                  {daySlots.map((slot) => {
                    const selected = selectedStart === slot.startUtc;
                    return (
                      <button
                        key={slot.startUtc}
                        type="button"
                        disabled={!slot.available}
                        onClick={() => setSelectedStart(slot.startUtc)}
                        className={`px-3 py-2 rounded-xl border text-left text-sm transition ${
                          selected
                            ? "border-blue-600 bg-blue-50 text-blue-900 ring-2 ring-blue-500"
                            : slot.available
                              ? "border-slate-300 hover:border-blue-400 text-slate-800"
                              : "border-slate-200 bg-slate-100 text-slate-400 line-through cursor-not-allowed"
                        }`}
                      >
                        <span className="block font-semibold">
                          {slot.pktStart} – {slot.pktEnd} PKT
                        </span>
                        {localDiffersFromPkt && (
                          <span className="block text-xs text-slate-500">
                            {localTime(slot.startUtc)} – {localTime(slot.endUtc)} your time
                          </span>
                        )}
                        {!slot.available && <span className="block text-xs">Booked</span>}
                      </button>
                    );
                  })}
                </div>
                {localDiffersFromPkt && (
                  <p className="text-xs text-slate-500 mt-2">Your local time zone: {localZone}</p>
                )}
              </div>
            </>
          )}

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Notes</label>
            <textarea
              rows={3}
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder="What would you like to discuss?"
              className="w-full px-4 py-2 border border-slate-300 rounded-xl focus:ring-2 focus:ring-blue-500 outline-none"
            />
          </div>
          {error && <p className="text-sm text-red-600">{error}</p>}
          <p className="text-xs text-slate-500">
            Your slot is reserved while you pay. Next you&apos;ll see the mentor&apos;s IBFT bank
            details and upload your payment proof; the session is confirmed once the payment is
            approved.
          </p>
          <button
            type="submit"
            disabled={loading || !selectedStart}
            className="w-full py-2.5 rounded-xl bg-blue-600 text-white font-semibold hover:bg-blue-500 disabled:bg-slate-400"
          >
            {loading ? "Reserving slot..." : "Reserve slot & continue to payment"}
          </button>
        </form>
      </div>
    </div>
  );
}
