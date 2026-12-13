import React, { useState, useEffect, useMemo, useCallback } from "react";
import PageHeader from "../../components/common/PageHeader";
import { cancelMentorBooking, fetchMyBookings } from "../../../src/api/bookingsApi";
import { getApiErrorMessage } from "../../../src/api/authApi";
import ServiceSearchPanel from "../../components/search/ServiceSearchPanel";
import MentorBookingModal from "../../components/bookings/MentorBookingModal";
import { VIEW_KEYS } from "../../constants/views";
import { normalizeApiRole } from "../../../src/api/apiUtils";

function canCancelBooking(booking) {
  const status = String(booking?.status ?? "").toLowerCase();
  return status === "pending" || status === "confirmed";
}

export default function MentorBookView({ onOpenProfile, navigateToView }) {
  const [bookings, setBookings] = useState([]);
  const [loading, setLoading] = useState(true);
  const [selectedMentor, setSelectedMentor] = useState(null);
  const [busyId, setBusyId] = useState(null);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const role = useMemo(
    () => normalizeApiRole(localStorage.getItem("role") ?? ""),
    []
  );
  const isEntrepreneur = role === "entrepreneur";
  const isMentor = role === "mentor";

  const reload = useCallback(() => {
    setLoading(true);
    return fetchMyBookings()
      .then(setBookings)
      .catch(() => setBookings([]))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    reload();
  }, [reload]);

  const cancelSession = async (booking) => {
    if (!canCancelBooking(booking)) return;
    if (
      !window.confirm(
        `Cancel this session with ${
          booking.counterpartName ?? booking.mentorName ?? "the other party"
        }?`
      )
    ) {
      return;
    }

    setBusyId(booking.id);
    setError("");
    setSuccess("");
    try {
      await cancelMentorBooking(booking.id);
      setSuccess("Session cancelled. The slot is available again.");
      await reload();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to cancel session."));
    } finally {
      setBusyId(null);
    }
  };

  const title = isMentor ? "My Sessions" : "Book 1-on-1 Sessions";
  const subtitle = isMentor
    ? "Incoming session requests from entrepreneurs. Fixed slots run 10:00–14:30 PKT (45 min)."
    : "Book a verified mentor. Slots are fixed daily in Pakistan time (10:00–14:30, 45 min).";

  return (
    <>
      <PageHeader title={title} icon="📅" subtitle={subtitle} />

      {error && (
        <div className="mb-4 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
        </div>
      )}
      {success && (
        <div className="mb-4 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-700">
          {success}
        </div>
      )}

      <div className="mb-8">
        <h3 className="font-semibold text-slate-900 mb-3">
          {isMentor ? "Incoming bookings" : "My bookings"}
        </h3>
        {loading ? (
          <p className="text-slate-500 text-sm">Loading bookings...</p>
        ) : bookings.length === 0 ? (
          <p className="text-slate-500 text-sm">
            {isMentor
              ? "No session requests yet. Add bank details and a session rate so entrepreneurs can book you after verification."
              : "No bookings yet. Search for a mentor below to reserve a slot."}
          </p>
        ) : (
          <div className="grid gap-3 sm:grid-cols-2">
            {bookings.map((booking) => (
              <div key={booking.id} className="bg-white rounded-xl border border-slate-200 p-4">
                <p className="font-semibold text-slate-900">
                  {booking.counterpartName ?? booking.mentorName ?? (isMentor ? "Entrepreneur" : "Mentor session")}
                </p>
                <p className="text-sm text-slate-600">
                  {booking.date} · {booking.time}
                </p>
                <p className="text-xs text-slate-500 mt-1 capitalize">
                  {booking.status ?? "scheduled"}
                  {booking.paymentStatus ? ` · ${booking.paymentStatus}` : ""}
                </p>
                <div className="mt-2 flex flex-wrap gap-3">
                  {isEntrepreneur &&
                    String(booking.status).toLowerCase() === "pending" &&
                    booking.orderId &&
                    navigateToView && (
                      <button
                        type="button"
                        onClick={() =>
                          navigateToView(VIEW_KEYS.BOOKING_CHECKOUT, {
                            bookingId: booking.id,
                            orderId: booking.orderId,
                          })
                        }
                        className="text-xs font-semibold text-blue-700 underline"
                      >
                        {booking.paymentStatus === "PendingVerification"
                          ? "View payment"
                          : "Pay & upload proof"}
                      </button>
                    )}
                  {canCancelBooking(booking) && (
                    <button
                      type="button"
                      disabled={busyId === booking.id}
                      onClick={() => cancelSession(booking)}
                      className="text-xs font-semibold text-red-700 underline disabled:opacity-60"
                    >
                      {busyId === booking.id ? "Cancelling…" : "Cancel session"}
                    </button>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {isEntrepreneur && (
        <>
          <ServiceSearchPanel
            defaultType="mentor"
            title="Mentors"
            onOpenProfile={(provider) => setSelectedMentor(provider)}
          />

          {selectedMentor && (
            <MentorBookingModal
              mentor={selectedMentor}
              onClose={() => setSelectedMentor(null)}
              navigateToView={navigateToView}
              onSuccess={() =>
                fetchMyBookings().then(setBookings).catch(() => setBookings([]))
              }
            />
          )}
        </>
      )}

      {isMentor && (
        <div className="rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm text-slate-600 space-y-2">
          <p>
            Session slots are system-fixed (six 45-minute windows each day, Pakistan time). You do not
            set a custom calendar.
          </p>
          <p>
            To become bookable: complete profile → add IBFT bank details → set a session rate under
            Service Pricing (or hourly rate) → wait for admin verification.
          </p>
          {navigateToView && (
            <div className="flex flex-wrap gap-3 pt-1">
              <button
                type="button"
                onClick={() => navigateToView(VIEW_KEYS.PROFILE_SETTINGS)}
                className="text-sm font-semibold text-blue-700 underline"
              >
                Profile & bank details
              </button>
              <button
                type="button"
                onClick={() => navigateToView(VIEW_KEYS.PROFILE_PRICING)}
                className="text-sm font-semibold text-blue-700 underline"
              >
                Service pricing
              </button>
            </div>
          )}
        </div>
      )}

      {!isEntrepreneur && !isMentor && (
        <p className="text-sm text-slate-500">
          1-on-1 mentor booking is available for entrepreneur accounts.
        </p>
      )}
    </>
  );
}
