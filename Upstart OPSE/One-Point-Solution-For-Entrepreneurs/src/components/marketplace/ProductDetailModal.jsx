import React, { useEffect, useMemo, useState } from "react";
import { createPortal } from "react-dom";
import ProductImageGallery, { toImageUrls } from "./ProductImageGallery";
import { getApiErrorMessage } from "../../api/authApi";
import { formatPricePerUnit } from "../../constants/productUnits";

export function BestSellerBadge({ className = "" }) {
  return (
    <span
      className={`inline-flex items-center gap-1 rounded-full border border-amber-300 bg-amber-50 px-2 py-0.5 text-[10px] font-bold uppercase tracking-wide text-amber-800 ${className}`}
    >
      <span aria-hidden="true">★</span> Best Seller
    </span>
  );
}

/** Stock summary shared by cards and the detail view. */
export function describeStock(item) {
  const unit = item.unitOfMeasure ? ` ${item.unitOfMeasure}` : "";
  if (!item.inStock) {
    return { tone: "out", label: "Out of stock", max: 0 };
  }
  if (item.availableQuantity == null) {
    return { tone: "ok", label: "In stock", max: 99 };
  }
  const available = Number(item.availableQuantity);
  if (item.isLowStock || available <= 10) {
    return { tone: "low", label: `Only ${available}${unit} left`, max: available };
  }
  return { tone: "ok", label: `${available}${unit} in stock`, max: available };
}

const toneClass = {
  ok: "text-emerald-700",
  low: "text-amber-700",
  out: "text-red-600",
};

function Row({ label, children }) {
  if (children == null || children === "") {
    return null;
  }
  return (
    <div className="flex justify-between gap-4 border-b border-slate-100 py-2 text-sm">
      <dt className="text-slate-500">{label}</dt>
      <dd className="text-right font-medium text-slate-900">{children}</dd>
    </div>
  );
}

/**
 * Product detail view: gallery, title, category, price, description, vendor, unit, stock, Add to Cart.
 * `onAddToCart(item, quantity)` should return a promise; rejections are shown inline.
 */
export default function ProductDetailModal({
  item,
  onClose,
  onAddToCart,
  addToCartLabel = "Add to Cart",
  canAddToCart = true,
  footerNote = "",
  onViewCart,
}) {
  const [quantity, setQuantity] = useState(1);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [added, setAdded] = useState(false);

  const stock = useMemo(() => describeStock(item), [item]);
  const images = useMemo(
    () => (item.images?.length ? item.images : toImageUrls(item.imageUrls)),
    [item]
  );
  const maxQty = Math.max(1, stock.max);
  const hasSale = item.effectivePrice < item.price;
  const currency = item.currency || "PKR";

  useEffect(() => {
    const onKey = (e) => {
      // The image lightbox handles its own Escape; ignore when it is on top.
      if (e.key === "Escape" && !document.querySelector("[data-image-lightbox]")) {
        onClose?.();
      }
    };
    window.addEventListener("keydown", onKey);
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => {
      window.removeEventListener("keydown", onKey);
      document.body.style.overflow = previousOverflow;
    };
  }, [onClose]);

  const handleAdd = async () => {
    if (!onAddToCart) {
      return;
    }
    setBusy(true);
    setError("");
    setAdded(false);
    try {
      await onAddToCart(item, quantity);
      setAdded(true);
    } catch (err) {
      setError(getApiErrorMessage(err, err?.message || "Unable to add to cart."));
    } finally {
      setBusy(false);
    }
  };

  const modal = (
    <div
      className="fixed inset-0 z-50 flex items-stretch justify-center bg-slate-900/60 sm:items-center sm:p-4"
      onMouseDown={(e) => {
        if (e.target === e.currentTarget) onClose?.();
      }}
    >
      <div
        role="dialog"
        aria-modal="true"
        aria-label={item.name}
        className="relative flex max-h-full w-full max-w-4xl flex-col overflow-hidden bg-white shadow-2xl sm:rounded-2xl"
      >
        <button
          type="button"
          onClick={onClose}
          aria-label="Close product details"
          className="absolute right-3 top-3 z-10 flex h-9 w-9 items-center justify-center rounded-full bg-white/90 text-xl leading-none text-slate-700 shadow hover:bg-white"
        >
          ×
        </button>

        <div className="grid flex-1 gap-6 overflow-y-auto p-4 sm:p-6 md:grid-cols-2">
          <ProductImageGallery images={images} name={item.name} />

          <div className="min-w-0">
            <div className="flex flex-wrap items-center gap-2 pr-10">
              {item.categoryName && (
                <span className="rounded-md border border-blue-100 bg-blue-50 px-2 py-0.5 text-[11px] font-bold uppercase tracking-wide text-blue-700">
                  {item.categoryName}
                </span>
              )}
              {item.isBestSeller && <BestSellerBadge />}
            </div>

            <h2 className="mt-2 text-xl font-bold text-slate-900 sm:text-2xl">{item.name}</h2>
            {item.brandName && <p className="text-sm text-slate-500">by {item.brandName}</p>}

            <div className="mt-3 flex flex-wrap items-baseline gap-x-3 gap-y-1">
              <span className="text-2xl font-bold text-blue-900">
                {formatPricePerUnit(item.effectivePrice, item.unitOfMeasure, currency)}
              </span>
              {hasSale && (
                <>
                  <span className="text-sm text-slate-400 line-through">
                    {currency} {Number(item.price).toLocaleString()}
                  </span>
                  {item.discountPercent != null && (
                    <span className="rounded bg-red-50 px-1.5 py-0.5 text-xs font-semibold text-red-700">
                      -{Math.round(item.discountPercent)}%
                    </span>
                  )}
                </>
              )}
            </div>

            {(item.shortDescription || item.description) && (
              <p className="mt-4 whitespace-pre-line text-sm leading-relaxed text-slate-700">
                {item.description || item.shortDescription}
              </p>
            )}

            <dl className="mt-4">
              <Row label="Vendor">{item.vendorName}</Row>
              <Row label="Category">
                {[item.categoryName, item.subcategoryName].filter(Boolean).join(" › ")}
              </Row>
              <Row label="Unit of measure">{item.unitOfMeasure}</Row>
              <Row label="SKU">{item.sku}</Row>
              <Row label="Availability">
                <span className={toneClass[stock.tone]}>{stock.label}</span>
              </Row>
            </dl>

            {canAddToCart ? (
              <div className="mt-5 space-y-3">
                {stock.max > 0 && (
                  <div className="flex items-center gap-3">
                    <span className="text-sm text-slate-600">
                      Quantity{item.unitOfMeasure ? ` (${item.unitOfMeasure})` : ""}
                    </span>
                    <div className="flex items-center gap-1">
                      <button
                        type="button"
                        onClick={() => setQuantity((q) => Math.max(1, q - 1))}
                        disabled={quantity <= 1}
                        aria-label="Decrease quantity"
                        className="h-9 w-9 rounded-lg border border-slate-300 text-slate-700 hover:bg-slate-50 disabled:opacity-40"
                      >
                        −
                      </button>
                      <input
                        type="number"
                        min={1}
                        max={maxQty}
                        value={quantity}
                        aria-label="Quantity"
                        onChange={(e) => {
                          const next = Math.floor(Number(e.target.value) || 1);
                          setQuantity(Math.min(maxQty, Math.max(1, next)));
                        }}
                        className="h-9 w-16 rounded-lg border border-slate-300 text-center text-sm"
                      />
                      <button
                        type="button"
                        onClick={() => setQuantity((q) => Math.min(maxQty, q + 1))}
                        disabled={quantity >= maxQty}
                        aria-label="Increase quantity"
                        className="h-9 w-9 rounded-lg border border-slate-300 text-slate-700 hover:bg-slate-50 disabled:opacity-40"
                      >
                        +
                      </button>
                    </div>
                  </div>
                )}

                <div className="flex flex-wrap gap-2">
                  <button
                    type="button"
                    onClick={handleAdd}
                    disabled={busy || stock.max <= 0}
                    className="min-w-[160px] flex-1 rounded-xl bg-blue-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-500 disabled:cursor-not-allowed disabled:bg-slate-300"
                  >
                    {stock.max <= 0 ? "Out of Stock" : busy ? "Adding…" : addToCartLabel}
                  </button>
                  {added && onViewCart && (
                    <button
                      type="button"
                      onClick={onViewCart}
                      className="rounded-xl border border-slate-300 px-4 py-2.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
                    >
                      View cart
                    </button>
                  )}
                </div>

                {added && !error && (
                  <p className="text-sm text-emerald-700" role="status">
                    Added {quantity}
                    {item.unitOfMeasure ? ` ${item.unitOfMeasure}` : ""} to your cart.
                  </p>
                )}
                {error && (
                  <p className="text-sm text-red-600" role="alert">
                    {error}
                  </p>
                )}
                {footerNote && <p className="text-xs text-slate-500">{footerNote}</p>}
              </div>
            ) : (
              footerNote && <p className="mt-5 text-sm text-slate-500">{footerNote}</p>
            )}
          </div>
        </div>
      </div>
    </div>
  );

  return createPortal(modal, document.body);
}
