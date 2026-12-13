import React, { useCallback, useEffect, useMemo, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import ConfirmDialog from "../../components/products/ConfirmDialog";
import ProductStatusBadge from "../../components/products/ProductStatusBadge";
import InventoryStatusBadge from "../../components/products/InventoryStatusBadge";
import SmartSearchInput from "../../components/search/SmartSearchInput";
import { PERMISSIONS } from "../../constants/permissions";
import { BestSellerBadge } from "../../../src/components/marketplace/ProductDetailModal";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  activateVendorProduct,
  archiveVendorProduct,
  bulkActivate,
  bulkArchive,
  bulkDeactivate,
  deactivateVendorProduct,
  deleteVendorProduct,
  duplicateVendorProduct,
  fetchProductBrands,
  fetchProductCategories,
  exportVendorProductsCsv,
  fetchVendorProducts,
  publishVendorProduct,
  submitVendorProduct,
} from "../../../src/api/vendorProductsApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";

const STATUS_OPTIONS = [
  { value: "all", label: "All statuses" },
  { value: "Draft", label: "Draft" },
  { value: "PendingApproval", label: "Pending approval" },
  { value: "Published", label: "Published" },
  { value: "Rejected", label: "Rejected" },
  { value: "Inactive", label: "Inactive" },
  { value: "Archived", label: "Archived" },
];

const APPROVAL_OPTIONS = [
  { value: "all", label: "All approvals" },
  { value: "Draft", label: "Draft" },
  { value: "PendingApproval", label: "Pending" },
  { value: "Approved", label: "Approved" },
  { value: "Rejected", label: "Rejected" },
];

const STOCK_OPTIONS = [
  { value: "all", label: "All stock" },
  { value: "in_stock", label: "In stock" },
  { value: "low_stock", label: "Low stock" },
  { value: "out_of_stock", label: "Out of stock" },
];

function formatMoney(value, currency = "PKR") {
  return `${currency} ${Number(value || 0).toLocaleString(undefined, {
    minimumFractionDigits: 0,
    maximumFractionDigits: 2,
  })}`;
}

function formatDate(value) {
  if (!value) return "—";
  try {
    return new Date(value).toLocaleDateString();
  } catch {
    return "—";
  }
}

function thumbUrl(product) {
  const raw = product.images?.[0]?.imageUrl || product.imageUrls?.[0];
  return resolveMediaUrl(raw);
}

export default function VendorProductsListView({
  auth,
  onNavigate,
  viewParams = {},
  navigateToView,
}) {
  const canManage = Boolean(auth?.hasPermission?.(PERMISSIONS.MARKETPLACE_MANAGE));

  const [items, setItems] = useState([]);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [totalCount, setTotalCount] = useState(0);
  const [search, setSearch] = useState(viewParams.search || "");
  const [categoryId, setCategoryId] = useState(viewParams.categoryId || "all");
  const [brandId, setBrandId] = useState(viewParams.brandId || "all");
  const [status, setStatus] = useState(viewParams.status || "all");
  const [approvalStatus, setApprovalStatus] = useState(viewParams.approvalStatus || "all");
  const [stockStatus, setStockStatus] = useState(viewParams.stockStatus || "all");
  const [sortBy, setSortBy] = useState(viewParams.sortBy || "updated");
  const [sortDir, setSortDir] = useState(viewParams.sortDir || "desc");
  const [categories, setCategories] = useState([]);
  const [brands, setBrands] = useState([]);
  const [selected, setSelected] = useState(() => new Set());
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [confirm, setConfirm] = useState(null);

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  const loadLookups = useCallback(async () => {
    try {
      const [cats, brandRows] = await Promise.all([
        fetchProductCategories(),
        fetchProductBrands(),
      ]);
      setCategories(cats);
      setBrands(brandRows);
    } catch {
      setCategories([]);
      setBrands([]);
    }
  }, []);

  const load = useCallback(async () => {
    if (!canManage) return;
    setLoading(true);
    setError("");
    try {
      const result = await fetchVendorProducts({
        page,
        pageSize,
        search: search.trim() || undefined,
        categoryId: categoryId !== "all" ? Number(categoryId) : undefined,
        brandId: brandId !== "all" ? Number(brandId) : undefined,
        status: status !== "all" ? status : undefined,
        approvalStatus: approvalStatus !== "all" ? approvalStatus : undefined,
        stockStatus: stockStatus !== "all" ? stockStatus : undefined,
        sortBy,
        sortDir,
      });
      setItems(result.items);
      setTotalCount(result.totalCount);
      setSelected(new Set());
    } catch (err) {
      setItems([]);
      setTotalCount(0);
      setError(getApiErrorMessage(err, "Unable to load products."));
    } finally {
      setLoading(false);
    }
  }, [
    canManage,
    page,
    pageSize,
    search,
    categoryId,
    brandId,
    status,
    approvalStatus,
    stockStatus,
    sortBy,
    sortDir,
  ]);

  useEffect(() => {
    loadLookups();
  }, [loadLookups]);

  useEffect(() => {
    const t = setTimeout(load, 250);
    return () => clearTimeout(t);
  }, [load]);

  useEffect(() => {
    setPage(1);
  }, [search, categoryId, brandId, status, approvalStatus, stockStatus, sortBy, sortDir]);

  const flatCategories = useMemo(() => {
    const rows = [];
    categories.forEach((cat) => {
      rows.push(cat);
      (cat.children || []).forEach((child) => {
        rows.push({ ...child, name: `${cat.name} / ${child.name}` });
      });
    });
    return rows;
  }, [categories]);

  const allSelected = items.length > 0 && items.every((item) => selected.has(item.id));

  const toggleAll = () => {
    if (allSelected) {
      setSelected(new Set());
      return;
    }
    setSelected(new Set(items.map((item) => item.id)));
  };

  const toggleOne = (id) => {
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  };

  const runAction = async (fn, successMsg) => {
    setBusy(true);
    setError("");
    setMessage("");
    try {
      await fn();
      setMessage(successMsg);
      setConfirm(null);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Action failed."));
      setConfirm(null);
    } finally {
      setBusy(false);
    }
  };

  const openDetail = (productId) => {
    navigateToView?.("products-detail", { productId });
  };

  const openEdit = (productId) => {
    navigateToView?.("products-form", { productId });
  };

  if (!canManage) {
    return (
      <>
        <PageHeader
          title="Access Denied"
          icon="🔒"
          subtitle="You do not have permission to manage products."
        />
        <div className="max-w-xl rounded-xl bg-white p-8 shadow-md">
          <p className="text-slate-600">
            Your current role cannot manage the products console. Contact an administrator if you
            need access.
          </p>
          <button
            type="button"
            onClick={() => onNavigate?.("/marketplace")}
            className="mt-4 rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500"
          >
            Browse marketplace
          </button>
        </div>
      </>
    );
  }

  return (
    <>
      <PageHeader
        title="Manage Products"
        icon="📋"
        subtitle="Search, filter, and maintain your product catalog."
      />

      <div className="mb-4 flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => onNavigate?.("/products/new")}
          className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500"
        >
          Add product
        </button>
        <button
          type="button"
          onClick={() => onNavigate?.("/products")}
          className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700"
        >
          Dashboard
        </button>
        <button
          type="button"
          onClick={() => onNavigate?.("/products/inventory")}
          className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700"
        >
          Inventory
        </button>
        <button
          type="button"
          disabled={busy}
          onClick={async () => {
            setBusy(true);
            setError("");
            try {
              await exportVendorProductsCsv({
                search: search.trim() || undefined,
                categoryId: categoryId !== "all" ? Number(categoryId) : undefined,
                brandId: brandId !== "all" ? Number(brandId) : undefined,
                status: status !== "all" ? status : undefined,
                approvalStatus: approvalStatus !== "all" ? approvalStatus : undefined,
                stockStatus: stockStatus !== "all" ? stockStatus : undefined,
                sortBy,
                sortDir,
              });
              setMessage("CSV export downloaded.");
            } catch (err) {
              setError(getApiErrorMessage(err, "Unable to export CSV."));
            } finally {
              setBusy(false);
            }
          }}
          className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 disabled:opacity-50"
        >
          Export CSV
        </button>
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}
      {message && <p className="mb-3 text-sm text-emerald-700">{message}</p>}

      <div className="mb-4 flex flex-wrap gap-3">
        <SmartSearchInput
          value={search}
          onChange={setSearch}
          placeholder="Search name, SKU, brand, category…"
          types="product,category"
          className="min-w-[200px] flex-1"
          showSuggestions
        />
        <select
          value={categoryId}
          onChange={(e) => setCategoryId(e.target.value)}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
        >
          <option value="all">All categories</option>
          {flatCategories.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
        <select
          value={brandId}
          onChange={(e) => setBrandId(e.target.value)}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
        >
          <option value="all">All brands</option>
          {brands.map((b) => (
            <option key={b.id} value={b.id}>
              {b.name}
            </option>
          ))}
        </select>
        <select
          value={status}
          onChange={(e) => setStatus(e.target.value)}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
        >
          {STATUS_OPTIONS.map((o) => (
            <option key={o.value} value={o.value}>
              {o.label}
            </option>
          ))}
        </select>
        <select
          value={approvalStatus}
          onChange={(e) => setApprovalStatus(e.target.value)}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
        >
          {APPROVAL_OPTIONS.map((o) => (
            <option key={o.value} value={o.value}>
              {o.label}
            </option>
          ))}
        </select>
        <select
          value={stockStatus}
          onChange={(e) => setStockStatus(e.target.value)}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
        >
          {STOCK_OPTIONS.map((o) => (
            <option key={o.value} value={o.value}>
              {o.label}
            </option>
          ))}
        </select>
        <select
          value={`${sortBy}:${sortDir}`}
          onChange={(e) => {
            const [by, dir] = e.target.value.split(":");
            setSortBy(by);
            setSortDir(dir);
          }}
          className="rounded-xl border border-slate-300 px-3 py-2 text-sm"
        >
          <option value="updated:desc">Updated ↓</option>
          <option value="updated:asc">Updated ↑</option>
          <option value="created:desc">Created ↓</option>
          <option value="created:asc">Created ↑</option>
          <option value="name:asc">Name A–Z</option>
          <option value="name:desc">Name Z–A</option>
          <option value="price:desc">Price ↓</option>
          <option value="price:asc">Price ↑</option>
          <option value="stock:desc">Stock ↓</option>
          <option value="stock:asc">Stock ↑</option>
        </select>
      </div>

      {selected.size > 0 && (
        <div className="mb-4 flex flex-wrap items-center gap-2 rounded-xl border border-blue-200 bg-blue-50 px-4 py-3">
          <span className="text-sm font-medium text-slate-800">{selected.size} selected</span>
          <button
            type="button"
            disabled={busy}
            onClick={() =>
              runAction(
                () => bulkActivate({ productIds: [...selected] }),
                "Selected products activated."
              )
            }
            className="rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-500 disabled:opacity-50"
          >
            Activate
          </button>
          <button
            type="button"
            disabled={busy}
            onClick={() =>
              runAction(
                () => bulkDeactivate({ productIds: [...selected] }),
                "Selected products deactivated."
              )
            }
            className="rounded-lg bg-slate-700 px-3 py-1.5 text-xs font-semibold text-white hover:bg-slate-600 disabled:opacity-50"
          >
            Deactivate
          </button>
          <button
            type="button"
            disabled={busy}
            onClick={() =>
              setConfirm({
                title: "Archive selected products?",
                message: `${selected.size} product(s) will be archived.`,
                danger: true,
                onConfirm: () =>
                  runAction(
                    () => bulkArchive({ productIds: [...selected] }),
                    "Selected products archived."
                  ),
              })
            }
            className="rounded-lg bg-orange-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-orange-500 disabled:opacity-50"
          >
            Archive
          </button>
        </div>
      )}

      <div className="overflow-x-auto rounded-xl bg-white shadow-md">
        {loading ? (
          <div className="p-8 text-center text-slate-500">Loading products…</div>
        ) : (
          <table className="w-full min-w-[1100px]">
            <thead className="border-b border-slate-200 bg-slate-100">
              <tr>
                <th className="px-4 py-3 text-left">
                  <input type="checkbox" checked={allSelected} onChange={toggleAll} />
                </th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Image</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Name</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">SKU</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Category</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Brand</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Price</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Available Stock</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Units Sold</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Inventory</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Best Seller</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Status</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Visibility</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Approval</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Updated</th>
                <th className="px-3 py-3 text-left text-sm font-semibold text-slate-900">Actions</th>
              </tr>
            </thead>
            <tbody>
              {items.map((product) => {
                const img = thumbUrl(product);
                return (
                  <tr key={product.id} className="border-b border-slate-100 hover:bg-slate-50">
                    <td className="px-4 py-3">
                      <input
                        type="checkbox"
                        checked={selected.has(product.id)}
                        onChange={() => toggleOne(product.id)}
                      />
                    </td>
                    <td className="px-3 py-3">
                      {img ? (
                        <img
                          src={img}
                          alt=""
                          className="h-10 w-10 rounded-lg object-cover"
                        />
                      ) : (
                        <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-slate-100 text-[10px] text-slate-400">
                          N/A
                        </div>
                      )}
                    </td>
                    <td className="px-3 py-3 text-sm font-medium text-slate-900">
                      <div className="flex flex-wrap items-center gap-2">
                        <button
                          type="button"
                          onClick={() => openDetail(product.id)}
                          className="text-left hover:text-blue-700 hover:underline"
                        >
                          {product.name}
                        </button>
                        {(product.isLowStock ||
                          product.inventoryStatus === "Low Stock") && (
                          <InventoryStatusBadge status="Low Stock" />
                        )}
                      </div>
                    </td>
                    <td className="px-3 py-3 text-sm text-slate-600">{product.sku || "—"}</td>
                    <td className="px-3 py-3 text-sm text-slate-600">
                      {product.categoryName || "—"}
                    </td>
                    <td className="px-3 py-3 text-sm text-slate-600">{product.brandName || "—"}</td>
                    <td className="px-3 py-3 text-sm text-slate-900">
                      {formatMoney(product.salePrice ?? product.price, product.currency)}
                    </td>
                    <td className="px-3 py-3 text-sm">
                      <span
                        className={
                          product.isOutOfStock || product.availableQuantity <= 0
                            ? "font-semibold text-red-700"
                            : product.isLowStock
                              ? "font-medium text-amber-700"
                              : "text-slate-700"
                        }
                      >
                        {product.availableQuantity ?? product.currentQuantity}
                      </span>
                    </td>
                    <td className="px-3 py-3 text-sm text-slate-700">
                      {product.unitsSold ?? 0}
                    </td>
                    <td className="px-3 py-3">
                      <InventoryStatusBadge
                        status={product.inventoryStatus}
                        availableQuantity={product.availableQuantity}
                        isLowStock={product.isLowStock}
                        isOutOfStock={product.isOutOfStock}
                        manageStock={product.manageStock}
                      />
                    </td>
                    <td className="px-3 py-3">
                      {product.isBestSeller ? (
                        <BestSellerBadge />
                      ) : (
                        <span className="text-xs text-slate-400">—</span>
                      )}
                    </td>
                    <td className="px-3 py-3">
                      <ProductStatusBadge status={product.status} />
                    </td>
                    <td className="px-3 py-3">
                      <ProductStatusBadge
                        status={product.isActive ? "Active" : "Inactive"}
                      />
                    </td>
                    <td className="px-3 py-3">
                      <ProductStatusBadge
                        kind="approval"
                        approvalStatus={product.approvalStatus}
                      />
                    </td>
                    <td className="px-3 py-3 text-xs text-slate-500">
                      {formatDate(product.updatedAt)}
                    </td>
                    <td className="px-3 py-3">
                      <div className="flex flex-wrap gap-1">
                        <button
                          type="button"
                          onClick={() => openDetail(product.id)}
                          className="rounded-lg border border-slate-200 px-2 py-1 text-[11px] font-medium text-slate-700 hover:bg-slate-100"
                        >
                          View
                        </button>
                        <button
                          type="button"
                          onClick={() => openEdit(product.id)}
                          className="rounded-lg border border-slate-200 px-2 py-1 text-[11px] font-medium text-slate-700 hover:bg-slate-100"
                        >
                          Edit
                        </button>
                        <button
                          type="button"
                          disabled={busy}
                          onClick={() =>
                            runAction(
                              async () => {
                                const copy = await duplicateVendorProduct(product.id);
                                if (copy?.id) openEdit(copy.id);
                              },
                              "Product duplicated."
                            )
                          }
                          className="rounded-lg border border-slate-200 px-2 py-1 text-[11px] font-medium text-slate-700 hover:bg-slate-100 disabled:opacity-50"
                        >
                          Duplicate
                        </button>
                        {(product.status === "Draft" || product.status === "Rejected") && (
                          <button
                            type="button"
                            disabled={busy}
                            onClick={() =>
                              runAction(
                                () => submitVendorProduct(product.id),
                                "Submitted for approval."
                              )
                            }
                            className="rounded-lg bg-amber-600 px-2 py-1 text-[11px] font-semibold text-white hover:bg-amber-500 disabled:opacity-50"
                          >
                            Submit
                          </button>
                        )}
                        {product.approvalStatus === "Approved" &&
                          product.status !== "Published" &&
                          product.status !== "Inactive" && (
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() =>
                                runAction(
                                  () => publishVendorProduct(product.id),
                                  "Product published."
                                )
                              }
                              className="rounded-lg bg-emerald-600 px-2 py-1 text-[11px] font-semibold text-white hover:bg-emerald-500 disabled:opacity-50"
                            >
                              Publish
                            </button>
                          )}
                        {!product.isActive &&
                          product.status !== "Deleted" &&
                          product.status !== "Archived" &&
                          product.status !== "Draft" &&
                          product.status !== "PendingApproval" &&
                          product.status !== "Rejected" && (
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() =>
                                runAction(
                                  () => activateVendorProduct(product.id),
                                  "Product activated — now visible in marketplace."
                                )
                              }
                              className="rounded-lg bg-emerald-600 px-2 py-1 text-[11px] font-semibold text-white hover:bg-emerald-500 disabled:opacity-50"
                            >
                              Activate
                            </button>
                          )}
                        {(product.isActive || product.status === "Published") && (
                          <button
                            type="button"
                            disabled={busy}
                            onClick={() =>
                              setConfirm({
                                title: "Deactivate product?",
                                message: `"${product.name}" will be hidden from the marketplace. You can activate it again later.`,
                                danger: false,
                                onConfirm: () =>
                                  runAction(
                                    () => deactivateVendorProduct(product.id),
                                    "Product deactivated — hidden from marketplace."
                                  ),
                              })
                            }
                            className="rounded-lg border border-slate-300 px-2 py-1 text-[11px] font-medium text-slate-700 hover:bg-slate-100 disabled:opacity-50"
                          >
                            Deactivate
                          </button>
                        )}
                        <button
                          type="button"
                          disabled={busy}
                          onClick={() =>
                            setConfirm({
                              title: "Archive product?",
                              message: `"${product.name}" will be archived.`,
                              danger: true,
                              onConfirm: () =>
                                runAction(
                                  () => archiveVendorProduct(product.id),
                                  "Product archived."
                                ),
                            })
                          }
                          className="rounded-lg border border-orange-200 px-2 py-1 text-[11px] font-medium text-orange-700 hover:bg-orange-50 disabled:opacity-50"
                        >
                          Archive
                        </button>
                        <button
                          type="button"
                          disabled={busy}
                          onClick={() =>
                            setConfirm({
                              title: "Delete product?",
                              message: `"${product.name}" will be permanently removed.`,
                              danger: true,
                              onConfirm: () =>
                                runAction(
                                  () => deleteVendorProduct(product.id),
                                  "Product deleted."
                                ),
                            })
                          }
                          className="rounded-lg border border-red-200 px-2 py-1 text-[11px] font-medium text-red-700 hover:bg-red-50 disabled:opacity-50"
                        >
                          Delete
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })}
              {items.length === 0 && (
                <tr>
                  <td colSpan={15} className="px-6 py-10 text-center text-slate-500">
                    No products found.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        )}
      </div>

      <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
        <p className="text-sm text-slate-600">
          {totalCount} product{totalCount === 1 ? "" : "s"} · Page {page} of {totalPages}
        </p>
        <div className="flex gap-2">
          <button
            type="button"
            disabled={page <= 1 || loading}
            onClick={() => setPage((p) => Math.max(1, p - 1))}
            className="rounded-xl border border-slate-300 px-3 py-1.5 text-sm disabled:opacity-40"
          >
            Previous
          </button>
          <button
            type="button"
            disabled={page >= totalPages || loading}
            onClick={() => setPage((p) => p + 1)}
            className="rounded-xl border border-slate-300 px-3 py-1.5 text-sm disabled:opacity-40"
          >
            Next
          </button>
        </div>
      </div>

      <ConfirmDialog
        open={Boolean(confirm)}
        title={confirm?.title}
        message={confirm?.message}
        danger={confirm?.danger}
        busy={busy}
        onCancel={() => setConfirm(null)}
        onConfirm={() => confirm?.onConfirm?.()}
      />
    </>
  );
}
