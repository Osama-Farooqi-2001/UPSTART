import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import ProductStatusBadge from "../../components/products/ProductStatusBadge";
import InventoryStatusBadge from "../../components/products/InventoryStatusBadge";
import SmartSearchInput from "../../components/search/SmartSearchInput";
import { BestSellerBadge } from "../../../src/components/marketplace/ProductDetailModal";
import { PERMISSIONS } from "../../constants/permissions";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  adjustVendorInventory,
  fetchInventoryMovements,
  fetchLowStockInventory,
  fetchVendorInventory,
} from "../../../src/api/vendorProductsApi";

function formatDate(value) {
  if (!value) return "—";
  try {
    return new Date(value).toLocaleString();
  } catch {
    return String(value);
  }
}

export default function VendorInventoryView({ auth, onNavigate }) {
  const canManage = Boolean(auth?.hasPermission?.(PERMISSIONS.MARKETPLACE_MANAGE));

  const [items, setItems] = useState([]);
  const [movements, setMovements] = useState([]);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [search, setSearch] = useState("");
  const [lowStockOnly, setLowStockOnly] = useState(false);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [adjustTarget, setAdjustTarget] = useState(null);
  const [adjustForm, setAdjustForm] = useState({
    movementType: "Add",
    quantity: "1",
    reason: "",
    notes: "",
  });

  const previewNextStock = () => {
    if (!adjustTarget) return null;
    const qty = Number(adjustForm.quantity);
    if (!Number.isFinite(qty) || qty < 0) return null;
    const current = Number(adjustTarget.currentQuantity) || 0;
    if (adjustForm.movementType === "Add" || adjustForm.movementType === "Return") {
      return current + qty;
    }
    if (adjustForm.movementType === "Remove") {
      return Math.max(0, current - qty);
    }
    if (adjustForm.movementType === "Correct") {
      return qty;
    }
    return null;
  };

  const pageSize = 20;

  const load = useCallback(async () => {
    if (!canManage) return;
    setLoading(true);
    setError("");
    try {
      if (lowStockOnly) {
        const rows = await fetchLowStockInventory();
        const filtered = search.trim()
          ? rows.filter(
              (r) =>
                r.name?.toLowerCase().includes(search.trim().toLowerCase()) ||
                r.sku?.toLowerCase().includes(search.trim().toLowerCase())
            )
          : rows;
        setItems(filtered);
        setTotalCount(filtered.length);
      } else {
        const result = await fetchVendorInventory({
          page,
          pageSize,
          search: search.trim() || undefined,
          stockStatus: undefined,
          sortBy: "stock",
          sortDir: "asc",
        });
        setItems(result.items);
        setTotalCount(result.totalCount);
      }

      const mov = await fetchInventoryMovements({ page: 1, pageSize: 30 });
      setMovements(mov.items);
    } catch (err) {
      setItems([]);
      setMovements([]);
      setError(getApiErrorMessage(err, "Unable to load inventory."));
    } finally {
      setLoading(false);
    }
  }, [canManage, lowStockOnly, page, search]);

  useEffect(() => {
    const t = setTimeout(load, 250);
    return () => clearTimeout(t);
  }, [load]);

  useEffect(() => {
    setPage(1);
  }, [search, lowStockOnly]);

  const openAdjust = (item) => {
    setAdjustTarget(item);
    setAdjustForm({
      movementType: "Add",
      quantity: "1",
      reason: "",
      notes: "",
    });
  };

  const submitAdjust = async (e) => {
    e.preventDefault();
    if (!adjustTarget) return;
    setBusy(true);
    setError("");
    setMessage("");
    try {
      await adjustVendorInventory({
        productId: adjustTarget.id,
        movementType: adjustForm.movementType,
        quantity: Number(adjustForm.quantity) || 0,
        reason: adjustForm.reason.trim() || undefined,
        notes: adjustForm.notes.trim() || undefined,
        rowVersion: adjustTarget.rowVersion || undefined,
      });
      setMessage("Inventory adjusted.");
      setAdjustTarget(null);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to adjust inventory."));
    } finally {
      setBusy(false);
    }
  };

  if (!canManage) {
    return (
      <>
        <PageHeader title="Access Denied" icon="🔒" subtitle="Inventory requires marketplace:manage." />
        <div className="max-w-xl rounded-xl bg-white p-8 shadow-md">
          <p className="text-slate-600">Your role cannot manage inventory.</p>
        </div>
      </>
    );
  }

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <>
      <PageHeader
        title="Inventory"
        icon="📊"
        subtitle="Monitor stock levels and record inventory movements."
      />

      <div className="mb-4 flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => onNavigate?.("/products")}
          className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700"
        >
          Products dashboard
        </button>
        <button
          type="button"
          onClick={() => onNavigate?.("/products/manage")}
          className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700"
        >
          Manage products
        </button>
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}
      {message && <p className="mb-3 text-sm text-emerald-700">{message}</p>}

      <div className="mb-4 flex flex-wrap items-center gap-3">
        <SmartSearchInput
          value={search}
          onChange={setSearch}
          placeholder="Search name or SKU…"
          types="product"
          className="min-w-[220px] flex-1"
        />
        <label className="flex items-center gap-2 text-sm text-slate-700">
          <input
            type="checkbox"
            checked={lowStockOnly}
            onChange={(e) => setLowStockOnly(e.target.checked)}
          />
          Low stock only
        </label>
      </div>

      <div className="mb-8 overflow-x-auto rounded-xl bg-white shadow-md">
        {loading ? (
          <div className="p-8 text-center text-slate-500">Loading inventory…</div>
        ) : (
          <table className="w-full min-w-[800px]">
            <thead className="border-b border-slate-200 bg-slate-100">
              <tr>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Product</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">SKU</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Current</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Available</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Reserved</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Threshold</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Inventory</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Best Seller</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Listing</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Actions</th>
              </tr>
            </thead>
            <tbody>
              {items.map((item) => (
                <tr key={item.id} className="border-b border-slate-100 hover:bg-slate-50">
                  <td className="px-4 py-3 text-sm font-medium text-slate-900">
                    <div className="flex flex-wrap items-center gap-2">
                      <span>{item.name}</span>
                      {(item.isLowStock || item.inventoryStatus === "Low Stock") && (
                        <InventoryStatusBadge status="Low Stock" />
                      )}
                    </div>
                  </td>
                  <td className="px-4 py-3 text-sm text-slate-600">{item.sku || "—"}</td>
                  <td className="px-4 py-3 text-sm">{item.currentQuantity}</td>
                  <td
                    className={`px-4 py-3 text-sm ${
                      item.isOutOfStock || item.availableQuantity <= 0
                        ? "font-semibold text-red-700"
                        : item.isLowStock
                          ? "font-semibold text-amber-700"
                          : ""
                    }`}
                  >
                    {item.availableQuantity}
                  </td>
                  <td className="px-4 py-3 text-sm">{item.reservedQuantity}</td>
                  <td className="px-4 py-3 text-sm">{item.stockThreshold}</td>
                  <td className="px-4 py-3">
                    <InventoryStatusBadge
                      status={item.inventoryStatus}
                      availableQuantity={item.availableQuantity}
                      isLowStock={item.isLowStock}
                      isOutOfStock={item.isOutOfStock}
                      manageStock={item.manageStock}
                    />
                  </td>
                  <td className="px-4 py-3">
                    {item.isBestSeller ? (
                      <BestSellerBadge />
                    ) : (
                      <span className="text-xs text-slate-400">—</span>
                    )}
                  </td>
                  <td className="px-4 py-3">
                    <ProductStatusBadge status={item.status} />
                  </td>
                  <td className="px-4 py-3">
                    <button
                      type="button"
                      onClick={() => openAdjust(item)}
                      className="rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-blue-500"
                    >
                      Restock / Adjust
                    </button>
                  </td>
                </tr>
              ))}
              {items.length === 0 && (
                <tr>
                  <td colSpan={10} className="px-6 py-8 text-center text-slate-500">
                    No inventory rows found.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        )}
      </div>

      {!lowStockOnly && (
        <div className="mb-8 flex items-center justify-between">
          <p className="text-sm text-slate-600">
            {totalCount} items · Page {page} of {totalPages}
          </p>
          <div className="flex gap-2">
            <button
              type="button"
              disabled={page <= 1}
              onClick={() => setPage((p) => p - 1)}
              className="rounded-xl border border-slate-300 px-3 py-1.5 text-sm disabled:opacity-40"
            >
              Previous
            </button>
            <button
              type="button"
              disabled={page >= totalPages}
              onClick={() => setPage((p) => p + 1)}
              className="rounded-xl border border-slate-300 px-3 py-1.5 text-sm disabled:opacity-40"
            >
              Next
            </button>
          </div>
        </div>
      )}

      <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
        <h3 className="mb-3 text-base font-semibold text-slate-900">Recent movements</h3>
        {!movements.length ? (
          <p className="text-sm text-slate-500">No movements yet.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[700px] text-sm">
              <thead>
                <tr className="border-b border-slate-200 text-left text-slate-600">
                  <th className="py-2 pr-3">When</th>
                  <th className="py-2 pr-3">Product</th>
                  <th className="py-2 pr-3">Type</th>
                  <th className="py-2 pr-3">Change</th>
                  <th className="py-2 pr-3">Reason</th>
                </tr>
              </thead>
              <tbody>
                {movements.map((m) => (
                  <tr key={m.id} className="border-b border-slate-100">
                    <td className="py-2 pr-3 text-xs text-slate-500">{formatDate(m.createdAt)}</td>
                    <td className="py-2 pr-3">{m.productName || `#${m.productId}`}</td>
                    <td className="py-2 pr-3">{m.transactionType}</td>
                    <td className="py-2 pr-3">
                      {m.previousQuantity} → {m.newQuantity} ({m.quantityChanged >= 0 ? "+" : ""}
                      {m.quantityChanged})
                    </td>
                    <td className="py-2 pr-3 text-slate-600">{m.reason || m.notes || "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {adjustTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
          <form
            onSubmit={submitAdjust}
            className="w-full max-w-md rounded-xl bg-white p-6 shadow-xl"
          >
            <h3 className="text-lg font-semibold text-slate-900">Restock / adjust inventory</h3>
            <p className="mt-1 text-sm text-slate-600">
              {adjustTarget.name} · current available stock{" "}
              <strong>{adjustTarget.availableQuantity ?? adjustTarget.currentQuantity}</strong>
            </p>
            <label className="mt-4 block text-sm font-medium text-slate-700">
              Movement type
              <select
                value={adjustForm.movementType}
                onChange={(e) =>
                  setAdjustForm((f) => ({ ...f, movementType: e.target.value }))
                }
                className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
              >
                <option value="Add">Add stock (increase by quantity)</option>
                <option value="Remove">Remove stock (decrease by quantity)</option>
                <option value="Correct">Set absolute stock quantity</option>
                <option value="Return">Return / restore stock</option>
              </select>
            </label>
            <p className="mt-1 text-xs text-slate-500">
              {adjustForm.movementType === "Correct"
                ? "Enter the new total on-hand quantity (absolute value)."
                : adjustForm.movementType === "Add" || adjustForm.movementType === "Return"
                  ? "Enter how many units to add to the current stock."
                  : "Enter how many units to remove from the current stock."}
            </p>
            <label className="mt-3 block text-sm font-medium text-slate-700">
              {adjustForm.movementType === "Correct" ? "New stock quantity" : "Quantity"}
              <input
                type="number"
                min="0"
                step="1"
                required
                value={adjustForm.quantity}
                onChange={(e) =>
                  setAdjustForm((f) => ({ ...f, quantity: e.target.value }))
                }
                className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
              />
            </label>
            {previewNextStock() != null && (
              <p className="mt-2 text-sm text-slate-700">
                New available stock will be approximately{" "}
                <strong>{previewNextStock()}</strong> (before reserved holds).
              </p>
            )}
            <label className="mt-3 block text-sm font-medium text-slate-700">
              Reason
              <input
                value={adjustForm.reason}
                onChange={(e) =>
                  setAdjustForm((f) => ({ ...f, reason: e.target.value }))
                }
                className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
              />
            </label>
            <label className="mt-3 block text-sm font-medium text-slate-700">
              Notes
              <textarea
                rows={2}
                value={adjustForm.notes}
                onChange={(e) =>
                  setAdjustForm((f) => ({ ...f, notes: e.target.value }))
                }
                className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
              />
            </label>
            <p className="mt-2 text-xs text-slate-500">
              Concurrency token: {adjustTarget.rowVersion ? "present" : "none"}
            </p>
            <div className="mt-5 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setAdjustTarget(null)}
                className="rounded-xl border border-slate-300 px-4 py-2 text-sm"
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={busy}
                className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-50"
              >
                {busy ? "Saving…" : "Apply"}
              </button>
            </div>
          </form>
        </div>
      )}
    </>
  );
}
