import React from "react";

const STYLES = {
  "In Stock": "bg-emerald-100 text-emerald-800 border-emerald-200",
  "Low Stock": "bg-amber-100 text-amber-900 border-amber-300",
  "Out of Stock": "bg-red-100 text-red-800 border-red-300",
};

/**
 * Professional e-commerce inventory status badge.
 * Prefer `status` from the API; otherwise derive from available qty + flags.
 */
export default function InventoryStatusBadge({
  status,
  availableQuantity,
  isLowStock,
  isOutOfStock,
  manageStock = true,
  className = "",
}) {
  let label = status;
  if (!label) {
    if (manageStock === false) {
      label = "In Stock";
    } else if (isOutOfStock || availableQuantity <= 0) {
      label = "Out of Stock";
    } else if (isLowStock || availableQuantity <= 10) {
      label = "Low Stock";
    } else {
      label = "In Stock";
    }
  }

  const styles = STYLES[label] || "bg-slate-100 text-slate-700 border-slate-200";

  return (
    <span
      className={`inline-flex items-center rounded-full border px-2.5 py-0.5 text-[11px] font-semibold tracking-wide ${styles} ${className}`}
    >
      {label}
    </span>
  );
}
