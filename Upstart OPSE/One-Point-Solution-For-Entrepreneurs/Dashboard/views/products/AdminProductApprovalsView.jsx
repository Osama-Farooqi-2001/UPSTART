import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import ConfirmDialog from "../../components/products/ConfirmDialog";
import ProductStatusBadge from "../../components/products/ProductStatusBadge";
import InventoryStatusBadge from "../../components/products/InventoryStatusBadge";
import SmartSearchInput from "../../components/search/SmartSearchInput";
import { BestSellerBadge } from "../../../src/components/marketplace/ProductDetailModal";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  approveProduct,
  fetchPendingProductApprovals,
  rejectProduct,
} from "../../../src/api/vendorProductsApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";

function formatMoney(value, currency = "PKR") {
  return `${currency} ${Number(value || 0).toLocaleString()}`;
}

function formatDate(value) {
  if (!value) return "—";
  try {
    return new Date(value).toLocaleString();
  } catch {
    return String(value);
  }
}

export default function AdminProductApprovalsView({ auth, onNavigate, navigateToView }) {
  const [items, setItems] = useState([]);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [search, setSearch] = useState("");
  const [expandedId, setExpandedId] = useState(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [rejectTarget, setRejectTarget] = useState(null);
  const [rejectReason, setRejectReason] = useState("");
  const [confirmApprove, setConfirmApprove] = useState(null);

  const pageSize = 20;

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const result = await fetchPendingProductApprovals({
        page,
        pageSize,
        search: search.trim() || undefined,
      });
      setItems(result.items);
      setTotalCount(result.totalCount);
    } catch (err) {
      setItems([]);
      setTotalCount(0);
      setError(getApiErrorMessage(err, "Unable to load pending approvals."));
    } finally {
      setLoading(false);
    }
  }, [page, search]);

  useEffect(() => {
    const t = setTimeout(load, 250);
    return () => clearTimeout(t);
  }, [load]);

  useEffect(() => {
    setPage(1);
  }, [search]);

  const handleApprove = async (id) => {
    setBusy(true);
    setError("");
    setMessage("");
    try {
      await approveProduct(id);
      setMessage("Product approved and published.");
      setConfirmApprove(null);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to approve product."));
      setConfirmApprove(null);
    } finally {
      setBusy(false);
    }
  };

  const handleReject = async () => {
    if (!rejectTarget) return;
    if (!rejectReason.trim()) {
      setError("A rejection reason is required.");
      return;
    }
    setBusy(true);
    setError("");
    setMessage("");
    try {
      await rejectProduct(rejectTarget.id, { reason: rejectReason.trim() });
      setMessage("Product rejected.");
      setRejectTarget(null);
      setRejectReason("");
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to reject product."));
    } finally {
      setBusy(false);
    }
  };

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <>
      <PageHeader
        title="Product Approvals"
        icon="✅"
        subtitle="Review vendor submissions awaiting approval."
      />

      <div className="mb-4 flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => onNavigate?.("/products")}
          className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700"
        >
          Products console
        </button>
        <button
          type="button"
          onClick={() => onNavigate?.("/products/inventory")}
          className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700"
        >
          All-vendor inventory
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

      <div className="mb-4 max-w-md">
        <SmartSearchInput
          value={search}
          onChange={setSearch}
          placeholder="Search pending products…"
          types="product"
        />
      </div>

      <div className="overflow-hidden rounded-xl bg-white shadow-md">
        {loading ? (
          <div className="p-8 text-center text-slate-500">Loading queue…</div>
        ) : (
          <table className="w-full">
            <thead className="border-b border-slate-200 bg-slate-100">
              <tr>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Product</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Vendor</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Price</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Stock</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Inventory</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Best Seller</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Submitted</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Status</th>
                <th className="px-4 py-3 text-left text-sm font-semibold text-slate-900">Actions</th>
              </tr>
            </thead>
            <tbody>
              {items.map((item) => {
                const img = resolveMediaUrl(item.images?.[0]?.imageUrl || item.imageUrls?.[0]);
                const open = expandedId === item.id;
                return (
                  <React.Fragment key={item.id}>
                    <tr className="border-b border-slate-100 hover:bg-slate-50">
                      <td className="px-4 py-3">
                        <div className="flex items-center gap-3">
                          {img ? (
                            <img src={img} alt="" className="h-10 w-10 rounded-lg object-cover" />
                          ) : (
                            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-slate-100 text-[10px] text-slate-400">
                              N/A
                            </div>
                          )}
                          <div>
                            <button
                              type="button"
                              onClick={() => setExpandedId(open ? null : item.id)}
                              className="text-left text-sm font-medium text-blue-700 hover:underline"
                            >
                              {item.name}
                            </button>
                            <p className="text-xs text-slate-500">{item.sku || "No SKU"}</p>
                          </div>
                        </div>
                      </td>
                      <td className="px-4 py-3 text-sm text-slate-700">
                        {item.vendorName || item.vendorId || "—"}
                      </td>
                      <td className="px-4 py-3 text-sm">
                        {formatMoney(item.salePrice ?? item.price, item.currency)}
                      </td>
                      <td className="px-4 py-3 text-sm">{item.availableQuantity}</td>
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
                      <td className="px-4 py-3 text-xs text-slate-500">
                        {formatDate(item.updatedAt || item.createdAt)}
                      </td>
                      <td className="px-4 py-3">
                        <ProductStatusBadge
                          kind="approval"
                          approvalStatus={item.approvalStatus}
                        />
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex flex-wrap gap-1">
                          <button
                            type="button"
                            onClick={() => setExpandedId(open ? null : item.id)}
                            className="rounded-lg border border-slate-200 px-2 py-1 text-[11px] font-medium text-slate-700"
                          >
                            {open ? "Hide" : "Detail"}
                          </button>
                          <button
                            type="button"
                            disabled={busy}
                            onClick={() => setConfirmApprove(item)}
                            className="rounded-lg bg-emerald-600 px-2 py-1 text-[11px] font-semibold text-white hover:bg-emerald-500 disabled:opacity-50"
                          >
                            Approve
                          </button>
                          <button
                            type="button"
                            disabled={busy}
                            onClick={() => {
                              setRejectTarget(item);
                              setRejectReason("");
                            }}
                            className="rounded-lg bg-red-600 px-2 py-1 text-[11px] font-semibold text-white hover:bg-red-500 disabled:opacity-50"
                          >
                            Reject
                          </button>
                          <button
                            type="button"
                            onClick={() =>
                              navigateToView?.("products-detail", { productId: item.id })
                            }
                            className="rounded-lg border border-slate-200 px-2 py-1 text-[11px] font-medium text-slate-700"
                          >
                            Open
                          </button>
                        </div>
                      </td>
                    </tr>
                    {open && (
                      <tr className="border-b border-slate-100 bg-slate-50">
                        <td colSpan={7} className="px-6 py-4 text-sm text-slate-700">
                          <div className="grid gap-3 md:grid-cols-2">
                            <p>
                              <span className="font-medium">Category:</span>{" "}
                              {item.categoryName || "—"}
                              {item.subcategoryName ? ` / ${item.subcategoryName}` : ""}
                            </p>
                            <p>
                              <span className="font-medium">Brand:</span> {item.brandName || "—"}
                            </p>
                            <p className="md:col-span-2">
                              <span className="font-medium">Short description:</span>{" "}
                              {item.shortDescription || "—"}
                            </p>
                            <p className="md:col-span-2 whitespace-pre-wrap">
                              <span className="font-medium">Description:</span>{" "}
                              {item.description || "—"}
                            </p>
                            {auth?.isSuperAdmin || auth?.role === "admin" ? (
                              <p>
                                <span className="font-medium">Cost:</span>{" "}
                                {item.costPrice != null
                                  ? formatMoney(item.costPrice, item.currency)
                                  : "—"}
                              </p>
                            ) : null}
                          </div>
                        </td>
                      </tr>
                    )}
                  </React.Fragment>
                );
              })}
              {items.length === 0 && (
                <tr>
                  <td colSpan={7} className="px-6 py-10 text-center text-slate-500">
                    No products pending approval.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        )}
      </div>

      <div className="mt-4 flex items-center justify-between">
        <p className="text-sm text-slate-600">
          {totalCount} pending · Page {page} of {totalPages}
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

      <ConfirmDialog
        open={Boolean(confirmApprove)}
        title="Approve product?"
        message={
          confirmApprove
            ? `"${confirmApprove.name}" will be approved and published.`
            : undefined
        }
        confirmLabel="Approve"
        busy={busy}
        onCancel={() => setConfirmApprove(null)}
        onConfirm={() => handleApprove(confirmApprove.id)}
      />

      {rejectTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
          <div className="w-full max-w-md rounded-xl bg-white p-6 shadow-xl">
            <h3 className="text-lg font-semibold text-slate-900">Reject product</h3>
            <p className="mt-1 text-sm text-slate-600">{rejectTarget.name}</p>
            <label className="mt-4 block text-sm font-medium text-slate-700">
              Reason *
              <textarea
                rows={3}
                value={rejectReason}
                onChange={(e) => setRejectReason(e.target.value)}
                className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
                placeholder="Explain what needs to change…"
              />
            </label>
            <div className="mt-5 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setRejectTarget(null)}
                className="rounded-xl border border-slate-300 px-4 py-2 text-sm"
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={busy}
                onClick={handleReject}
                className="rounded-xl bg-red-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-50"
              >
                {busy ? "Rejecting…" : "Reject"}
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
