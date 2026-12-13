import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import { VIEW_KEYS } from "../../constants/views";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  clearCart,
  fetchCart,
  removeCartItem,
  updateCartItemQuantity,
} from "../../../src/api/cartApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";
import { formatPricePerUnit, formatQuantityWithUnit } from "../../../src/constants/productUnits";

export default function CartView({ navigateToView }) {
  const [cart, setCart] = useState({
    items: [],
    grandTotal: 0,
    itemCount: 0,
    vendorId: null,
    vendorName: null,
    isSingleVendor: true,
  });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [busyId, setBusyId] = useState(null);
  const [clearing, setClearing] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      setCart(await fetchCart());
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load cart."));
      setCart({
        items: [],
        grandTotal: 0,
        itemCount: 0,
        vendorId: null,
        vendorName: null,
        isSingleVendor: true,
      });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const setQty = async (item, nextQty) => {
    setBusyId(item.productId);
    setError("");
    try {
      if (nextQty <= 0) {
        setCart(await removeCartItem(item.productId));
      } else {
        setCart(await updateCartItemQuantity(item.productId, nextQty));
      }
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to update quantity."));
    } finally {
      setBusyId(null);
    }
  };

  const remove = async (productId) => {
    setBusyId(productId);
    setError("");
    try {
      setCart(await removeCartItem(productId));
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to remove item."));
    } finally {
      setBusyId(null);
    }
  };

  const handleClear = async () => {
    setClearing(true);
    setError("");
    try {
      setCart(await clearCart());
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to clear cart."));
    } finally {
      setClearing(false);
    }
  };

  const hasBlockedItems = cart.items.some(
    (item) => !item.isPurchasable || item.quantity > item.availableQuantity
  );
  const multiVendorBlocked = cart.items.length > 0 && cart.isSingleVendor === false;
  const canCheckout = cart.items.length > 0 && !hasBlockedItems && !multiVendorBlocked;

  return (
    <>
      <PageHeader
        title="Cart"
        icon="🧺"
        subtitle="One vendor per order — add products from a single seller, then checkout."
      />

      {error && (
        <div className="mb-3 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
        </div>
      )}

      {loading ? (
        <p className="py-12 text-center text-slate-500">Loading cart…</p>
      ) : cart.items.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 py-12 text-center text-slate-500">
          Your cart is empty. Browse the marketplace to add products.
        </div>
      ) : (
        <div className="space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-indigo-100 bg-indigo-50/60 px-4 py-3">
            <p className="text-sm text-slate-800">
              <span className="font-semibold text-indigo-900">Vendor: </span>
              {cart.vendorName || cart.items[0]?.vendorName || "Selected seller"}
            </p>
            <button
              type="button"
              disabled={clearing}
              onClick={handleClear}
              className="text-xs font-semibold text-rose-700 hover:underline disabled:opacity-50"
            >
              {clearing ? "Clearing…" : "Clear cart"}
            </button>
          </div>

          {multiVendorBlocked && (
            <div className="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
              This cart contains products from more than one vendor. Remove items or clear the cart
              before checkout.
            </div>
          )}

          <ul className="divide-y divide-slate-100 overflow-hidden rounded-xl border border-slate-200 bg-white">
            {cart.items.map((item) => {
              const img = resolveMediaUrl(item.imageUrl);
              const capped = Math.min(item.quantity, item.availableQuantity || item.quantity);
              return (
                <li key={item.productId} className="flex flex-wrap items-center gap-4 p-4">
                  <div className="h-16 w-16 shrink-0 overflow-hidden rounded-lg bg-slate-100">
                    {img ? (
                      <img src={img} alt="" className="h-full w-full object-cover" />
                    ) : (
                      <div className="flex h-full items-center justify-center text-xs text-slate-400">
                        No img
                      </div>
                    )}
                  </div>
                  <div className="min-w-[160px] flex-1">
                    <p className="font-medium text-slate-900">{item.productName}</p>
                    <p className="text-sm text-slate-500">
                      {formatPricePerUnit(item.unitPrice, item.unitOfMeasure)} · available{" "}
                      {formatQuantityWithUnit(item.availableQuantity, item.unitOfMeasure)}
                    </p>
                    {item.vendorName && (
                      <p className="text-xs text-slate-400">Sold by {item.vendorName}</p>
                    )}
                    {item.unitOfMeasure && (
                      <p className="text-xs text-slate-400">Unit: {item.unitOfMeasure}</p>
                    )}
                    {item.stockMessage ? (
                      <p className="text-xs font-medium text-amber-700">{item.stockMessage}</p>
                    ) : (
                      !item.isPurchasable && (
                        <p className="text-xs font-medium text-amber-700">
                          Not currently purchasable
                        </p>
                      )
                    )}
                  </div>
                  <div className="flex items-center gap-2">
                    <button
                      type="button"
                      disabled={busyId === item.productId}
                      onClick={() => setQty(item, capped - 1)}
                      className="h-8 w-8 rounded-lg border border-slate-300 text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                      −
                    </button>
                    <span className="min-w-[2rem] text-center text-sm font-medium">
                      {capped}
                      {item.unitOfMeasure && (
                        <span className="block text-[10px] font-normal text-slate-400">
                          {item.unitOfMeasure}
                        </span>
                      )}
                    </span>
                    <button
                      type="button"
                      disabled={
                        busyId === item.productId || capped >= (item.availableQuantity || 0)
                      }
                      onClick={() => setQty(item, capped + 1)}
                      className="h-8 w-8 rounded-lg border border-slate-300 text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                      +
                    </button>
                  </div>
                  <p className="w-28 text-right text-sm font-semibold text-slate-900">
                    PKR {Number(item.lineTotal).toLocaleString()}
                  </p>
                  <button
                    type="button"
                    disabled={busyId === item.productId}
                    onClick={() => remove(item.productId)}
                    className="text-xs font-medium text-red-600 hover:underline disabled:opacity-50"
                  >
                    Remove
                  </button>
                </li>
              );
            })}
          </ul>

          <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 bg-white px-5 py-4">
            <div>
              <p className="text-sm text-slate-500">{cart.itemCount} item(s)</p>
              <p className="text-xl font-bold text-slate-900">
                Total: PKR {Number(cart.grandTotal).toLocaleString()}
              </p>
            </div>
            <div className="text-right">
              <button
                type="button"
                disabled={!canCheckout}
                onClick={() => navigateToView?.(VIEW_KEYS.CHECKOUT)}
                className="rounded-xl bg-blue-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-500 disabled:cursor-not-allowed disabled:bg-slate-300"
              >
                Checkout
              </button>
              {!canCheckout && cart.items.length > 0 && (
                <p className="mt-1 text-xs text-amber-700">
                  {multiVendorBlocked
                    ? "Resolve multi-vendor items to continue."
                    : "Fix stock or availability issues to continue."}
                </p>
              )}
            </div>
          </div>
        </div>
      )}
    </>
  );
}
