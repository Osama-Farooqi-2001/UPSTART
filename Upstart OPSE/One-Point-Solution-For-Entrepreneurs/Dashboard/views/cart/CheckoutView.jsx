import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import { VIEW_KEYS } from "../../constants/views";
import { getApiErrorMessage } from "../../../src/api/authApi";
import { checkoutCart, fetchCart } from "../../../src/api/cartApi";
import { createStripeCheckout } from "../../../src/api/ordersApi";
import { formatQuantityWithUnit } from "../../../src/constants/productUnits";

export default function CheckoutView({ navigateToView }) {
  const [cart, setCart] = useState({
    items: [],
    grandTotal: 0,
    itemCount: 0,
    vendorId: null,
    vendorName: null,
    isSingleVendor: true,
  });
  const [shippingAddress, setShippingAddress] = useState("");
  const [loading, setLoading] = useState(true);
  const [placing, setPlacing] = useState(false);
  const [stripeLoading, setStripeLoading] = useState(false);
  const [error, setError] = useState("");
  const [placedOrder, setPlacedOrder] = useState(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      setCart(await fetchCart());
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load cart."));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const hasBlockedItems = cart.items.some(
    (item) => !item.isPurchasable || item.quantity > item.availableQuantity
  );
  const multiVendorBlocked = cart.items.length > 0 && cart.isSingleVendor === false;
  const canCheckout =
    cart.items.length > 0 && !hasBlockedItems && !multiVendorBlocked && !placedOrder;

  const placeOrder = async (e) => {
    e?.preventDefault?.();
    if (!cart.items.length) {
      setError("Your cart is empty.");
      return;
    }
    if (multiVendorBlocked) {
      setError(
        "Checkout requires all products in your cart to belong to the same vendor. Please remove items from other vendors or clear your cart."
      );
      return;
    }
    if (hasBlockedItems) {
      setError("Some items are out of stock or unavailable. Update your cart to continue.");
      return;
    }
    setPlacing(true);
    setError("");
    try {
      const result = await checkoutCart(shippingAddress.trim() || null);
      const order = result.orders?.[0] ?? null;
      setPlacedOrder(order);
      setCart({
        items: [],
        grandTotal: 0,
        itemCount: 0,
        vendorId: null,
        vendorName: null,
        isSingleVendor: true,
      });
    } catch (err) {
      setError(getApiErrorMessage(err, "Checkout failed."));
    } finally {
      setPlacing(false);
    }
  };

  const payWithStripe = async () => {
    if (!placedOrder?.orderId) {
      setError("Place the order first, then pay with Stripe.");
      return;
    }
    setStripeLoading(true);
    setError("");
    try {
      const origin = window.location.origin;
      const data = await createStripeCheckout(placedOrder.orderId, {
        successUrl: `${origin}/dashboard?path=/orders&payment=success&orderId=${encodeURIComponent(
          placedOrder.orderId
        )}`,
        cancelUrl: `${origin}/dashboard?path=/orders&payment=cancelled&orderId=${encodeURIComponent(
          placedOrder.orderId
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

  return (
    <>
      <PageHeader
        title="Checkout"
        icon="💳"
        subtitle="Single-vendor order — pay later via IBFT from Orders, or continue with Stripe Test Mode."
      />

      {error && (
        <div className="mb-3 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
        </div>
      )}

      {loading ? (
        <p className="py-12 text-center text-slate-500">Loading checkout…</p>
      ) : placedOrder ? (
        <div className="mx-auto max-w-lg space-y-4 rounded-xl border border-emerald-200 bg-white p-6">
          <h3 className="text-lg font-semibold text-slate-900">Order placed</h3>
          <p className="text-sm text-slate-600">
            Draft order <strong>{placedOrder.orderNumber}</strong> for{" "}
            <strong>PKR {Number(placedOrder.totalAmount).toLocaleString()}</strong> was created for
            one vendor. Payment is not confirmed until IBFT proof is verified or Stripe reports
            paid.
          </p>
          <button
            type="button"
            onClick={payWithStripe}
            disabled={stripeLoading}
            className="w-full rounded-xl bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-indigo-500 disabled:opacity-60"
          >
            {stripeLoading ? "Redirecting…" : "Pay with Stripe (Test Mode)"}
          </button>
          <button
            type="button"
            onClick={() => navigateToView?.(VIEW_KEYS.ORDERS)}
            className="w-full rounded-xl border border-slate-300 px-4 py-2 text-sm text-slate-700 hover:bg-slate-50"
          >
            Go to Orders (IBFT proof)
          </button>
        </div>
      ) : cart.items.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 py-12 text-center text-slate-500">
          Nothing to checkout.{" "}
          <button
            type="button"
            className="font-semibold text-blue-700 underline"
            onClick={() => navigateToView?.(VIEW_KEYS.CART)}
          >
            Back to cart
          </button>
        </div>
      ) : (
        <form onSubmit={placeOrder} className="grid gap-6 lg:grid-cols-[1fr_320px]">
          <div className="space-y-4 rounded-xl border border-slate-200 bg-white p-5">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h3 className="text-base font-semibold text-slate-900">Order summary</h3>
              <span className="rounded-full bg-indigo-50 px-3 py-1 text-xs font-semibold text-indigo-800">
                Vendor: {cart.vendorName || cart.items[0]?.vendorName || "One seller"}
              </span>
            </div>
            {multiVendorBlocked && (
              <p className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-900">
                Mixed vendors detected. Clear or edit your cart before placing the order.
              </p>
            )}
            <ul className="divide-y divide-slate-100">
              {cart.items.map((item) => (
                <li key={item.productId} className="flex justify-between gap-3 py-3 text-sm">
                  <span className="text-slate-800">
                    {item.productName} ×{" "}
                    {formatQuantityWithUnit(item.quantity, item.unitOfMeasure)}
                    {item.stockMessage && (
                      <span className="mt-0.5 block text-xs font-medium text-amber-700">
                        {item.stockMessage}
                      </span>
                    )}
                  </span>
                  <span className="font-medium text-slate-900">
                    PKR {Number(item.lineTotal).toLocaleString()}
                  </span>
                </li>
              ))}
            </ul>
            <label className="block text-sm text-slate-700">
              Shipping address (optional)
              <textarea
                value={shippingAddress}
                onChange={(e) => setShippingAddress(e.target.value)}
                rows={3}
                className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100"
                placeholder="Street, city, postal code…"
              />
            </label>
            <p className="text-xs text-slate-500">
              Checkout creates <strong>one Draft order</strong> for this vendor. Pay via Stripe here,
              or open Orders to upload IBFT proof. Amounts are calculated on the server.
            </p>
          </div>

          <aside className="h-fit rounded-xl border border-slate-200 bg-white p-5">
            <p className="text-sm text-slate-500">{cart.itemCount} item(s)</p>
            <p className="mt-1 text-2xl font-bold text-slate-900">
              PKR {Number(cart.grandTotal).toLocaleString()}
            </p>
            <button
              type="submit"
              disabled={placing || !canCheckout}
              className="mt-4 w-full rounded-xl bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-500 disabled:cursor-not-allowed disabled:opacity-60"
            >
              {placing ? "Placing…" : "Place order"}
            </button>
            {!canCheckout && (
              <p className="mt-2 text-xs text-amber-700">
                {multiVendorBlocked
                  ? "Mixed-vendor cart — checkout disabled."
                  : "Fix stock or availability issues to continue."}
              </p>
            )}
            <button
              type="button"
              onClick={() => navigateToView?.(VIEW_KEYS.CART)}
              className="mt-2 w-full rounded-xl border border-slate-300 px-4 py-2 text-sm text-slate-700 hover:bg-slate-50"
            >
              Back to cart
            </button>
          </aside>
        </form>
      )}
    </>
  );
}
