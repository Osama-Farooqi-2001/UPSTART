import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import { VIEW_KEYS } from "../../constants/views";
import { getApiErrorMessage } from "../../../src/api/authApi";
import { cancelMentorBooking, fetchBookingCheckout } from "../../../src/api/bookingsApi";
import { createStripeCheckout, uploadIbftProof } from "../../../src/api/ordersApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";

const PROOF_TYPES = ["image/png", "image/jpeg", "application/pdf"];

const pktDateTime = (iso) =>
  new Date(iso).toLocaleString("en-GB", {
    timeZone: "Asia/Karachi",
    weekday: "short",
    day: "numeric",
    month: "short",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
  });

const pktTime = (iso) =>
  new Date(iso).toLocaleTimeString("en-GB", {
    timeZone: "Asia/Karachi",
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
  });

function Row({ label, value }) {
  if (!value) return null;
  return (
    <div className="flex justify-between gap-4 py-1.5 text-sm">
      <span className="text-slate-500">{label}</span>
      <span className="font-medium text-slate-900 break-all text-right">{value}</span>
    </div>
  );
}

/**
 * IBFT checkout for a reserved mentor session: bank instructions, payment proof upload
 * (PNG/JPG/PDF) and verification status. Reuses the orders IBFT proof endpoint.
 */
export default function BookingCheckoutView({ viewParams = {}, navigateToView }) {
  const bookingId = viewParams.bookingId ? Number(viewParams.bookingId) : null;

  const [checkout, setCheckout] = useState(null);
  const [loading, setLoading] = useState(true);
  const [uploading, setUploading] = useState(false);
  const [stripeLoading, setStripeLoading] = useState(false);
  const [cancelling, setCancelling] = useState(false);
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    if (!bookingId) {
      setLoading(false);
      setError("No booking selected.");
      return;
    }
    setLoading(true);
    setError("");
    try {
      setCheckout(await fetchBookingCheckout(bookingId));
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load booking checkout."));
    } finally {
      setLoading(false);
    }
  }, [bookingId]);

  useEffect(() => {
    load();
  }, [load]);

  const handleProof = async (file) => {
    if (!file || !PROOF_TYPES.includes(file.type)) {
      setError("Upload PNG, JPG, or PDF only.");
      return;
    }
    if (!checkout?.orderId) return;
    setUploading(true);
    setError("");
    try {
      await uploadIbftProof(checkout.orderId, file);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to upload payment proof."));
    } finally {
      setUploading(false);
    }
  };

  const handleStripe = async () => {
    if (!checkout?.orderId) return;
    setStripeLoading(true);
    setError("");
    try {
      const origin = window.location.origin;
      const data = await createStripeCheckout(checkout.orderId, {
        successUrl: `${origin}/dashboard?path=/mentor/checkout&payment=success&bookingId=${encodeURIComponent(
          checkout.bookingId
        )}`,
        cancelUrl: `${origin}/dashboard?path=/mentor/checkout&payment=cancelled&bookingId=${encodeURIComponent(
          checkout.bookingId
        )}`,
      });
      const url = data?.url ?? data?.checkoutUrl ?? data?.sessionUrl;
      if (!url) {
        throw new Error("Stripe checkout URL missing.");
      }
      window.location.href = url;
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to start Stripe checkout."));
      setStripeLoading(false);
    }
  };

  const handleCancelSession = async () => {
    if (!bookingId) return;
    if (!window.confirm("Cancel this mentor session and release the slot?")) return;
    setCancelling(true);
    setError("");
    try {
      await cancelMentorBooking(bookingId);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to cancel session."));
    } finally {
      setCancelling(false);
    }
  };

  const bookingStatus = String(checkout?.bookingStatus ?? "").toLowerCase();
  const paymentStatus = checkout?.paymentStatus ?? "";
  const released = ["cancelled", "rejected", "expired"].includes(bookingStatus);
  const confirmed = bookingStatus === "confirmed" || bookingStatus === "completed";
  const awaitingReview = !released && !confirmed && paymentStatus === "PendingVerification";
  const canUpload = !released && !confirmed && !awaitingReview && Boolean(checkout?.orderId);
  const canCancelSession =
    !released && (bookingStatus === "pending" || bookingStatus === "confirmed");
  const info = checkout?.paymentInstructions;

  return (
    <>
      <PageHeader
        title="Session checkout"
        icon="💳"
        subtitle="Pay for your mentor session via IBFT and upload the transfer proof."
      />

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}

      {loading ? (
        <p className="py-12 text-center text-slate-500">Loading checkout…</p>
      ) : !checkout ? (
        <div className="rounded-xl border border-dashed border-slate-300 py-12 text-center text-slate-500">
          Booking not found.{" "}
          <button
            type="button"
            className="font-semibold text-blue-700 underline"
            onClick={() => navigateToView?.(VIEW_KEYS.MENTOR_BOOK)}
          >
            Back to sessions
          </button>
        </div>
      ) : (
        <div className="grid gap-6 lg:grid-cols-[1fr_320px]">
          <div className="space-y-5">
            <section className="rounded-xl border border-slate-200 bg-white p-5">
              <h3 className="text-base font-semibold text-slate-900">Session summary</h3>
              <div className="mt-2 divide-y divide-slate-100">
                <Row label="Mentor" value={checkout.mentorName} />
                <Row
                  label="When (PKT)"
                  value={`${pktDateTime(checkout.scheduledAt)} – ${pktTime(checkout.endsAt)}`}
                />
                <Row label="Duration" value={`${checkout.durationMinutes} minutes`} />
                <Row label="Booking status" value={checkout.bookingStatus} />
                {checkout.orderNumber && <Row label="Order" value={checkout.orderNumber} />}
                {checkout.paymentStatus && <Row label="Payment" value={checkout.paymentStatus} />}
              </div>
            </section>

            {confirmed && (
              <p className="rounded-xl bg-emerald-50 px-4 py-3 text-sm text-emerald-800">
                Payment approved — your session is confirmed.
              </p>
            )}

            {released && (
              <p className="rounded-xl bg-slate-100 px-4 py-3 text-sm text-slate-700">
                This booking is {checkout.bookingStatus.toLowerCase()} and the slot was released.
                {bookingStatus === "expired" && " No payment proof was uploaded in time."}
                {bookingStatus === "rejected" && " Your payment proof was rejected."} Please book a
                new slot if you still want this session.
              </p>
            )}

            {awaitingReview && (
              <p className="rounded-xl bg-amber-50 px-4 py-3 text-sm text-amber-900">
                Payment proof submitted. Your slot stays reserved while the mentor/admin verifies
                the transfer.
              </p>
            )}

            {checkout.requiresPayment && !confirmed && !released && info && (
              <section className="rounded-xl border border-slate-200 bg-white p-5">
                <h3 className="text-base font-semibold text-slate-900">IBFT bank instructions</h3>
                <div className="mt-2 divide-y divide-slate-100">
                  <Row label="Account title" value={info.accountTitle} />
                  <Row label="Bank" value={info.bankName} />
                  <Row label="Account number" value={info.accountNumber} />
                  <Row label="IBAN" value={info.iban} />
                  <Row label="Payment reference" value={info.reference} />
                  <Row
                    label="Amount"
                    value={`PKR ${Number(checkout.amount).toLocaleString()}`}
                  />
                </div>
                <p className="mt-3 text-xs text-slate-500">{info.message}</p>
              </section>
            )}

            {(checkout.paymentProofs ?? []).length > 0 && (
              <section className="rounded-xl border border-slate-200 bg-white p-5">
                <h3 className="text-base font-semibold text-slate-900">Uploaded proof</h3>
                <ul className="mt-2 space-y-1 text-sm">
                  {checkout.paymentProofs.map((proof) => (
                    <li key={proof.paymentProofId}>
                      <a
                        href={resolveMediaUrl(proof.fileUrl) ?? "#"}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="font-medium text-blue-700 underline"
                      >
                        {proof.originalFileName || "View proof"}
                      </a>
                      <span className="ml-2 text-xs text-slate-500">{proof.status}</span>
                      {proof.adminComment && (
                        <span className="ml-2 text-xs text-slate-500">— {proof.adminComment}</span>
                      )}
                    </li>
                  ))}
                </ul>
              </section>
            )}
          </div>

          <aside className="h-fit rounded-xl border border-slate-200 bg-white p-5">
            <p className="text-sm text-slate-500">{checkout.title}</p>
            <p className="mt-1 text-2xl font-bold text-slate-900">
              {checkout.requiresPayment
                ? `PKR ${Number(checkout.amount).toLocaleString()}`
                : "Free"}
            </p>

            {canUpload && checkout.reservationExpiresAt && (
              <p className="mt-3 rounded-lg bg-blue-50 px-3 py-2 text-xs text-blue-800">
                Slot reserved until {new Date(checkout.reservationExpiresAt).toLocaleString()}.
                Upload your IBFT proof before then or the slot is released.
              </p>
            )}

            {canUpload && (
              <label
                className={`mt-4 block w-full cursor-pointer rounded-xl bg-blue-600 px-4 py-2.5 text-center text-sm font-semibold text-white hover:bg-blue-500 ${
                  uploading ? "pointer-events-none opacity-60" : ""
                }`}
              >
                {uploading ? "Uploading…" : "Upload IBFT proof (PNG/JPG/PDF)"}
                <input
                  type="file"
                  accept=".png,.jpg,.jpeg,.pdf"
                  className="hidden"
                  disabled={uploading}
                  onChange={(e) => {
                    const file = e.target.files?.[0];
                    if (file) handleProof(file);
                    e.target.value = "";
                  }}
                />
              </label>
            )}

            {canUpload && (
              <button
                type="button"
                onClick={handleStripe}
                disabled={stripeLoading}
                className="mt-2 w-full rounded-xl bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-indigo-500 disabled:opacity-60"
              >
                {stripeLoading ? "Redirecting…" : "Pay with Stripe"}
              </button>
            )}

            {canCancelSession && (
              <button
                type="button"
                onClick={handleCancelSession}
                disabled={cancelling}
                className="mt-2 w-full rounded-xl border border-red-200 bg-red-50 px-4 py-2 text-sm font-semibold text-red-700 hover:bg-red-100 disabled:opacity-60"
              >
                {cancelling ? "Cancelling…" : "Cancel session"}
              </button>
            )}

            <button
              type="button"
              onClick={() => navigateToView?.(VIEW_KEYS.ORDERS)}
              className="mt-2 w-full rounded-xl border border-slate-300 px-4 py-2 text-sm text-slate-700 hover:bg-slate-50"
            >
              View my orders
            </button>
            <button
              type="button"
              onClick={() => navigateToView?.(VIEW_KEYS.MENTOR_BOOK)}
              className="mt-2 w-full rounded-xl border border-slate-300 px-4 py-2 text-sm text-slate-700 hover:bg-slate-50"
            >
              My sessions
            </button>
          </aside>
        </div>
      )}
    </>
  );
}
