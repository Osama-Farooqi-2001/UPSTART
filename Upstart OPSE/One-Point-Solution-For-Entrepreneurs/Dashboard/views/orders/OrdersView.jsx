import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import {
  fetchMyOrders,
  cancelOrder,
  uploadIbftProof,
  downloadOrderInvoice,
  paymentStatusBadgeClass,
  submitOrderPayment,
  fetchOrdersForPaymentReview,
  verifyOrderPayment,
} from "../../../src/api/ordersApi";
import { getApiErrorMessage } from "../../../src/api/authApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";

const PROOF_TYPES = ["image/png", "image/jpeg", "application/pdf"];

function lineItemsFor(order) {
  if (Array.isArray(order.lineItems) && order.lineItems.length)
  {
    return order.lineItems;
  }
  if (order.listingTitle) {
    return [{ title: order.listingTitle, quantity: 1, amount: order.totalAmount }];
  }
  return [];
}

function lineTitle(line) {
  return line.productName ?? line.title ?? line.listingTitle ?? "Item";
}

function lineQuantity(line) {
  if (!line.quantity) {
    return "";
  }
  return ` × ${line.quantity}${line.unitOfMeasure ? ` ${line.unitOfMeasure}` : ""}`;
}

function isExpired(order) {
  return String(order.status).toLowerCase() === "expired";
}

function isMentoring(order) {
  return Boolean(order.mentorBookingId) || String(order.orderType).toLowerCase() === "mentoring";
}

function holdsStock(order) {
  return (
    order.reservationState === "Reserved" &&
    order.reservationExpiresAt &&
    !order.isCancelled &&
    !isExpired(order)
  );
}

function statusBadgeClass(order) {
  return isExpired(order)
    ? "bg-slate-100 text-slate-600 border-slate-300"
    : paymentStatusBadgeClass(order.paymentStatusColor);
}

export default function OrdersView() {
  const [orders, setOrders] = useState([]);
  const [reviewOrders, setReviewOrders] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [cancelTarget, setCancelTarget] = useState(null);
  const [cancelReason, setCancelReason] = useState("");
  const [busyId, setBusyId] = useState(null);
  const [reviewComments, setReviewComments] = useState({});

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const [mine, review] = await Promise.all([
        fetchMyOrders(),
        // Empty for buyers; vendors/admins see proofs awaiting their decision.
        fetchOrdersForPaymentReview().catch(() => []),
      ]);
      setOrders(mine);
      setReviewOrders(review);
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load orders."));
    } finally {
      setLoading(false);
    }
  }, []);

  const handleReview = async (order, approved) => {
    setBusyId(order.orderId);
    setError("");
    try {
      await verifyOrderPayment(order.orderId, {
        approved,
        comment: reviewComments[order.orderId]?.trim(),
      });
      setReviewComments((prev) => ({ ...prev, [order.orderId]: "" }));
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to record the payment decision."));
    } finally {
      setBusyId(null);
    }
  };

  useEffect(() => {
    load();
  }, [load]);

  const handleInvoice = async (order) => {
    setBusyId(order.orderId);
    try {
      if (order.invoiceUrl) {
        window.open(order.invoiceUrl, "_blank", "noopener,noreferrer");
        return;
      }
      const blob = await downloadOrderInvoice(order.orderId);
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = `${order.invoiceNumber ?? order.orderNumber ?? "invoice"}.pdf`;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      setError(getApiErrorMessage(err, "Invoice download failed."));
    } finally {
      setBusyId(null);
    }
  };

  const handleProof = async (order, file) => {
    if (!file || !PROOF_TYPES.includes(file.type)) {
      setError("Upload PNG, JPG, or PDF only.");
      return;
    }
    setBusyId(order.orderId);
    setError("");
    try {
      await uploadIbftProof(order.orderId, file);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to upload payment proof."));
    } finally {
      setBusyId(null);
    }
  };

  const handleSubmitPayment = async (order) => {
    setBusyId(order.orderId);
    setError("");
    try {
      await submitOrderPayment(order.orderId);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to submit order for payment."));
    } finally {
      setBusyId(null);
    }
  };

  const submitCancel = async () => {
    if (!cancelTarget || !cancelReason.trim())
    {
      return;
    }
    setBusyId(cancelTarget.orderId);
    setError("");
    try {
      await cancelOrder(cancelTarget.orderId, cancelReason.trim());
      setCancelTarget(null);
      setCancelReason("");
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to cancel order."));
    } finally {
      setBusyId(null);
    }
  };

  return (
    <>
      <PageHeader title="Orders" icon="📦" subtitle="Track payments, upload IBFT proof, and download invoices." />
      {error && <p className="mb-4 text-sm text-red-600">{error}</p>}

      {reviewOrders.length > 0 && (
        <section className="mb-8 space-y-3" aria-label="Payments awaiting review">
          <h3 className="text-base font-semibold text-slate-900">
            Payments awaiting your review ({reviewOrders.length})
          </h3>
          {reviewOrders.map((order) => {
            const proofs = order.paymentProofs ?? [];
            return (
              <article
                key={order.orderId}
                className="rounded-xl border border-amber-200 bg-amber-50/60 p-5 shadow-sm"
              >
                <div className="flex flex-wrap items-start justify-between gap-2">
                  <div>
                    <p className="font-bold text-slate-900">{order.orderNumber}</p>
                    <p className="text-sm text-slate-600">
                      {order.listingTitle} · PKR {Number(order.totalAmount).toLocaleString()}
                    </p>
                  </div>
                  <span className="rounded-full border border-amber-300 bg-white px-3 py-1 text-xs font-bold text-amber-800">
                    Pending verification
                  </span>
                </div>

                <ul className="mt-3 space-y-1 text-sm text-slate-700">
                  {(order.lineItems ?? []).map((line, idx) => (
                    <li key={idx}>
                      {lineTitle(line)}
                      {lineQuantity(line)}
                    </li>
                  ))}
                </ul>

                <div className="mt-3 text-sm">
                  <p className="font-medium text-slate-800">Payment proof</p>
                  {proofs.length === 0 ? (
                    <p className="text-slate-500">No proof file attached.</p>
                  ) : (
                    <ul className="mt-1 space-y-1">
                      {proofs.map((proof) => (
                        <li key={proof.paymentProofId}>
                          <a
                            href={resolveMediaUrl(proof.fileUrl) ?? "#"}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="font-medium text-blue-700 underline"
                          >
                            {proof.originalFileName || "View proof"}
                          </a>
                          {proof.transactionReference && (
                            <span className="ml-2 text-xs text-slate-500">
                              Ref: {proof.transactionReference}
                            </span>
                          )}
                          <span className="ml-2 text-xs text-slate-400">{proof.status}</span>
                        </li>
                      ))}
                    </ul>
                  )}
                </div>

                <textarea
                  rows={2}
                  value={reviewComments[order.orderId] ?? ""}
                  onChange={(e) =>
                    setReviewComments((prev) => ({ ...prev, [order.orderId]: e.target.value }))
                  }
                  placeholder="Comment for the buyer (optional)…"
                  className="mt-3 w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm"
                />
                <div className="mt-3 flex flex-wrap gap-2">
                  <button
                    type="button"
                    disabled={busyId === order.orderId}
                    onClick={() => handleReview(order, true)}
                    className="rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-500 disabled:opacity-60"
                  >
                    Approve payment
                  </button>
                  <button
                    type="button"
                    disabled={busyId === order.orderId}
                    onClick={() => handleReview(order, false)}
                    className="rounded-xl border border-red-300 bg-white px-4 py-2 text-sm font-semibold text-red-700 hover:bg-red-50 disabled:opacity-60"
                  >
                    Reject
                  </button>
                </div>
              </article>
            );
          })}
        </section>
      )}

      {loading ? (
        <div className="py-12 text-center text-slate-500">Loading orders…</div>
      ) : orders.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white py-12 text-center text-slate-500">
          No orders yet.
        </div>
      ) : (
        <div className="space-y-4">
          {orders.map((order) => {
            const items = lineItemsFor(order);
            return (
              <article
                key={order.orderId}
                className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm"
              >
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                      Order
                    </p>
                    <h3 className="text-lg font-bold text-slate-900">
                      {order.orderNumber || `#${order.orderId}`}
                    </h3>
                    <p className="text-sm text-slate-500">
                      {order.createdDate ? new Date(order.createdDate).toLocaleString() : ""}
                    </p>
                  </div>
                  <span
                    className={`rounded-full border px-3 py-1 text-xs font-bold ${statusBadgeClass(order)}`}
                  >
                    {isExpired(order) ? "Expired" : (order.paymentStatus ?? "Pending")}
                  </span>
                </div>

                <ul className="mt-4 space-y-2 border-t border-slate-100 pt-4">
                  {items.map((line, idx) => (
                    <li key={idx} className="flex justify-between gap-3 text-sm text-slate-700">
                      <span>{lineTitle(line)}</span>
                      <span className="font-medium">
                        PKR {Number(line.unitPrice ?? line.amount ?? order.totalAmount).toLocaleString()}
                        {lineQuantity(line)}
                      </span>
                    </li>
                  ))}
                </ul>

                {holdsStock(order) && (
                  <p className="mt-3 rounded-lg bg-blue-50 px-3 py-2 text-xs text-blue-800">
                    {isMentoring(order) ? "Your session slot is reserved until" : "Stock is reserved for you until"}{" "}
                    {new Date(order.reservationExpiresAt).toLocaleString()}. Upload your IBFT proof
                    before then to keep the reservation.
                  </p>
                )}
                {isExpired(order) && (
                  <p className="mt-3 rounded-lg bg-slate-100 px-3 py-2 text-xs text-slate-700">
                    {isMentoring(order)
                      ? "This booking expired because no payment proof was uploaded in time, and the session slot was released. Book a new slot to continue."
                      : "This order expired because no payment proof was uploaded in time, and the reserved stock was released. Place a new order to buy these items."}
                  </p>
                )}

                <p className="mt-3 text-right text-sm font-semibold text-slate-900">
                  Total: PKR {order.totalAmount}
                </p>

                <div className="mt-4 flex flex-wrap gap-3 border-t border-slate-100 pt-4">
                  <button
                    type="button"
                    onClick={() => handleInvoice(order)}
                    disabled={busyId === order.orderId}
                    className="rounded-xl border border-blue-200 bg-blue-50 px-4 py-2 text-sm font-semibold text-blue-800 hover:bg-blue-100 disabled:opacity-60"
                  >
                    Download invoice
                  </button>

                  {!order.isCancelled && !isExpired(order) && String(order.status).toLowerCase() === "draft" && (
                    <button
                      type="button"
                      disabled={busyId === order.orderId}
                      onClick={() => handleSubmitPayment(order)}
                      className="rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-500 disabled:opacity-60"
                    >
                      Submit for payment
                    </button>
                  )}

                  {!order.isCancelled && !isExpired(order) && (
                    <>
                      {String(order.status).toLowerCase() !== "draft" && (
                        <label className="cursor-pointer rounded-xl border border-slate-200 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50">
                          Upload IBFT proof
                          <input
                            type="file"
                            accept=".png,.jpg,.jpeg,.pdf"
                            className="hidden"
                            onChange={(e) => {
                              const file = e.target.files?.[0];
                              if (file)
                              {
                                handleProof(order, file);
                              }
                              e.target.value = "";
                            }}
                          />
                        </label>
                      )}
                      <button
                        type="button"
                        onClick={() => setCancelTarget(order)}
                        className="rounded-xl border border-red-200 px-4 py-2 text-sm font-semibold text-red-700 hover:bg-red-50"
                      >
                        Cancel order
                      </button>
                    </>
                  )}
                </div>
              </article>
            );
          })}
        </div>
      )}

      {cancelTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4">
          <div className="w-full max-w-md rounded-xl bg-white p-6 shadow-xl">
            <h3 className="text-lg font-bold text-slate-900">Cancel order</h3>
            <p className="mt-1 text-sm text-slate-600">
              {cancelTarget.orderNumber || `#${cancelTarget.orderId}`} — please provide a reason.
            </p>
            <textarea
              rows={4}
              value={cancelReason}
              onChange={(e) => setCancelReason(e.target.value)}
              className="mt-4 w-full rounded-xl border border-slate-300 px-3 py-2"
              placeholder="Reason for cancellation…"
            />
            <div className="mt-4 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => {
                  setCancelTarget(null);
                  setCancelReason("");
                }}
                className="rounded-xl px-4 py-2 text-sm text-slate-600 hover:bg-slate-50"
              >
                Close
              </button>
              <button
                type="button"
                disabled={!cancelReason.trim() || busyId === cancelTarget.orderId}
                onClick={submitCancel}
                className="rounded-xl bg-red-600 px-4 py-2 text-sm font-semibold text-white hover:bg-red-500 disabled:bg-slate-400"
              >
                Confirm cancel
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
