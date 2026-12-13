import React, { useCallback, useEffect, useMemo, useState } from "react";
import Slider from "react-slick";
import PageHeader from "../../components/common/PageHeader";
import { PERMISSIONS } from "../../constants/permissions";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  adjustMarketplaceStock,
  createMarketplaceItem,
  deleteMarketplaceItem,
  fetchManagedMarketplaceItems,
  fetchProductUnits,
  MARKETPLACE_SORTS,
  updateMarketplaceItem,
  uploadMarketplaceImages,
} from "../../../src/api/marketplaceApi";
import { addOrUpdateCartItem } from "../../../src/api/cartApi";
import { VIEW_KEYS } from "../../constants/views";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";
import { PRODUCT_UNITS, formatQuantityWithUnit } from "../../../src/constants/productUnits";
import ProductCatalog from "../../../src/components/marketplace/ProductCatalog";
import ProductDetailModal, {
  BestSellerBadge,
} from "../../../src/components/marketplace/ProductDetailModal";
import ProductStatusBadge from "../../components/products/ProductStatusBadge";
import SmartSearchInput from "../../components/search/SmartSearchInput";

import "slick-carousel/slick/slick.css";
import "slick-carousel/slick/slick-theme.css";

const emptyForm = {
  name: "",
  sku: "",
  description: "",
  price: "",
  wholesalePrice: "",
  unitOfMeasure: "",
  isBestSeller: false,
  initialQuantity: "100",
  currentQuantity: "100",
  isActive: true,
};

function ProductGallery({ imageUrls, name }) {
  const urls = (imageUrls ?? []).map(resolveMediaUrl).filter(Boolean);
  if (!urls.length) {
    return (
      <div className="flex h-40 items-center justify-center rounded-xl bg-slate-100 text-sm text-slate-500">
        No image
      </div>
    );
  }
  if (urls.length === 1) {
    return (
      <img src={urls[0]} alt={name} className="h-40 w-full rounded-xl object-cover" />
    );
  }
  const settings = {
    dots: true,
    infinite: true,
    speed: 400,
    slidesToShow: 1,
    slidesToScroll: 1,
    arrows: true,
  };
  return (
    <div className="marketplace-thumb-slider overflow-hidden rounded-xl">
      <Slider {...settings}>
        {urls.map((url, i) => (
          <div key={`${url}-${i}`}>
            <img src={url} alt="" className="h-40 w-full object-cover" />
          </div>
        ))}
      </Slider>
    </div>
  );
}

function isLowStockItem(item) {
  if (item.isLowStock) {
    return true;
  }
  const initial = item.initialQuantity ?? 0;
  const current = item.currentQuantity ?? 0;
  return initial > 0 && current <= initial * 0.1;
}

function showAlert(message) {
  if (message && typeof window !== "undefined") {
    window.alert(message);
  }
}

export default function MarketplaceInventoryView({ auth, onNavigate, navigateToView }) {
  const canManage = Boolean(auth?.hasPermission?.(PERMISSIONS.MARKETPLACE_MANAGE));
  // Vendors land on Manage so their drafts/pending products are visible immediately.
  const [tab, setTab] = useState("manage");
  const [preferManageOnce, setPreferManageOnce] = useState(true);
  const [items, setItems] = useState([]);
  const [search, setSearch] = useState("");
  const [sort, setSort] = useState("Newest");
  const [units, setUnits] = useState(PRODUCT_UNITS);
  const [detailItem, setDetailItem] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [saving, setSaving] = useState(false);
  const [editingId, setEditingId] = useState(null);
  const [form, setForm] = useState(emptyForm);
  const [pendingFiles, setPendingFiles] = useState([]);

  const activeTab = canManage ? tab : "browse";

  useEffect(() => {
    if (canManage && preferManageOnce) {
      setTab("manage");
      setPreferManageOnce(false);
    }
  }, [canManage, preferManageOnce]);

  // Only the "Manage products" tab loads here; "Browse catalog" is driven by <ProductCatalog />.
  const load = useCallback(async () => {
    if (!(activeTab === "manage" && canManage)) {
      setLoading(false);
      return;
    }
    setLoading(true);
    setError("");
    try {
      setItems(await fetchManagedMarketplaceItems({ search, sort }));
    } catch (err) {
      setItems([]);
      setError(getApiErrorMessage(err, "Unable to load marketplace products."));
    } finally {
      setLoading(false);
    }
  }, [activeTab, canManage, search, sort]);

  useEffect(() => {
    const t = setTimeout(load, 250);
    return () => clearTimeout(t);
  }, [load]);

  useEffect(() => {
    let cancelled = false;
    fetchProductUnits().then((list) => {
      if (!cancelled) setUnits(list);
    });
    return () => {
      cancelled = true;
    };
  }, []);

  // A legacy product may carry a unit outside the standard list; keep it selectable until changed.
  const unitOptions = useMemo(
    () =>
      form.unitOfMeasure && !units.includes(form.unitOfMeasure)
        ? [form.unitOfMeasure, ...units]
        : units,
    [units, form.unitOfMeasure]
  );

  const displayItems = items;

  const resetForm = () => {
    setEditingId(null);
    setForm(emptyForm);
    setPendingFiles([]);
  };

  const openCreate = () => {
    resetForm();
    setTab("manage");
    setMessage("");
    setError("");
  };

  const openEdit = (item) => {
    setEditingId(item.id);
    setForm({
      name: item.name ?? "",
      sku: item.sku ?? "",
      description: item.description ?? "",
      price: String(item.price ?? ""),
      wholesalePrice:
        item.wholesalePrice == null || item.wholesalePrice === ""
          ? ""
          : String(item.wholesalePrice),
      unitOfMeasure: item.unitOfMeasure ?? "",
      isBestSeller: Boolean(item.isBestSeller),
      initialQuantity: String(item.initialQuantity ?? 100),
      currentQuantity: String(item.currentQuantity ?? 0),
      isActive: item.isActive !== false,
    });
    setPendingFiles([]);
    setTab("manage");
    setMessage("");
    setError("");
  };

  const handleFormChange = (e) => {
    const { name, value, type, checked } = e.target;
    setForm((prev) => ({ ...prev, [name]: type === "checkbox" ? checked : value }));
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    setMessage("");
    try {
      const price = Number(form.price);
      const wholesale =
        form.wholesalePrice === "" || form.wholesalePrice == null
          ? null
          : Number(form.wholesalePrice);
      if (!form.name.trim()) {
        throw new Error("Product name is required.");
      }
      if (Number.isNaN(price) || price < 0) {
        throw new Error("Enter a valid price.");
      }
      if (wholesale != null && (Number.isNaN(wholesale) || wholesale < 0)) {
        throw new Error("Enter a valid wholesale price.");
      }

      let saved;
      if (editingId) {
        saved = await updateMarketplaceItem(editingId, {
          name: form.name.trim(),
          sku: form.sku.trim() || undefined,
          description: form.description.trim() || undefined,
          price,
          wholesalePrice: wholesale,
          unitOfMeasure: form.unitOfMeasure.trim() || undefined,
          isBestSeller: form.isBestSeller,
          isActive: form.isActive,
          status: form.isActive ? "Published" : "Inactive",
        });
      } else {
        const initialQuantity = Math.max(1, Number(form.initialQuantity) || 100);
        const currentQuantity = Math.max(0, Number(form.currentQuantity) || initialQuantity);
        saved = await createMarketplaceItem({
          name: form.name.trim(),
          sku: form.sku.trim() || undefined,
          description: form.description.trim() || undefined,
          price,
          wholesalePrice: wholesale,
          unitOfMeasure: form.unitOfMeasure.trim() || undefined,
          isBestSeller: form.isBestSeller,
          initialQuantity,
          currentQuantity,
        });
      }

      if (pendingFiles.length > 0 && saved?.id) {
        saved = await uploadMarketplaceImages(saved.id, pendingFiles);
      }

      const okMsg = editingId
        ? "Product updated."
        : "Product saved to your inventory. It stays as a draft until submitted and approved — open Manage products or My Products to see it.";
      setMessage(okMsg);
      showAlert(okMsg);
      resetForm();
      setTab("manage");
      setPendingFiles([]);
      await load();
    } catch (err) {
      const msg = getApiErrorMessage(err, err?.message || "Unable to save product.");
      setError(msg);
      showAlert(msg);
    } finally {
      setSaving(false);
    }
  };

  const handleAdjust = async (item, delta) => {
    setError("");
    setMessage("");
    try {
      await adjustMarketplaceStock(item.id, {
        quantityDelta: delta,
        notes: delta > 0 ? "Stock restock" : "Stock reduction",
      });
      const okMsg = "Stock updated.";
      setMessage(okMsg);
      showAlert(okMsg);
      await load();
    } catch (err) {
      const msg = getApiErrorMessage(err, "Unable to adjust stock.");
      setError(msg);
      showAlert(msg);
    }
  };

  const handleDelete = async (item) => {
    if (!window.confirm(`Remove "${item.name}" from the marketplace?`)) {
      return;
    }
    setError("");
    setMessage("");
    try {
      await deleteMarketplaceItem(item.id);
      const okMsg = "Product removed from the marketplace.";
      setMessage(okMsg);
      showAlert(okMsg);
      if (editingId === item.id) {
        resetForm();
      }
      await load();
    } catch (err) {
      const msg = getApiErrorMessage(err, "Unable to remove product.");
      setError(msg);
      showAlert(msg);
    }
  };

  // Adds to the existing cart quantity; the API rejects amounts above available stock.
  const handleAddToCart = (item, quantity) =>
    addOrUpdateCartItem(item.id, quantity, { increment: true });

  const openCart = () => navigateToView?.(VIEW_KEYS.CART) || onNavigate?.("/cart");

  const inputClass =
    "w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";

  return (
    <>
      <PageHeader
        title="Marketplace"
        icon="🛒"
        subtitle={
          canManage
            ? "Browse live products, and manage your inventory, pricing, and images."
            : "Browse products listed by verified vendors."
        }
      />

      {!canManage && (
        <div className="mb-4 flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-800 shadow-sm">
          <span className="font-medium">Looking for Marketing or Courier packages?</span>
          <button
            type="button"
            onClick={() => onNavigate?.("/marketplace/services") || navigateToView?.(VIEW_KEYS.DISCOVER_SERVICES)}
            className="rounded-lg bg-slate-900 px-3 py-1.5 text-xs font-semibold text-white hover:bg-slate-800"
          >
            Discover Services
          </button>
          <button
            type="button"
            onClick={() => onNavigate?.("/marketplace/compare") || navigateToView?.(VIEW_KEYS.COMPARE_SERVICES)}
            className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-semibold text-slate-800 hover:bg-slate-50"
          >
            Compare Services
          </button>
        </div>
      )}

      {canManage && (
        <div className="mb-4 rounded-xl border border-blue-200 bg-blue-50 px-4 py-3 text-sm text-slate-800">
          <span className="font-medium">Use the new Products console</span> for drafts, approvals,
          variants, and inventory ledger.{" "}
          <button
            type="button"
            onClick={() => onNavigate?.("/products")}
            className="font-semibold text-blue-700 underline hover:text-blue-600"
          >
            Open Products console
          </button>
        </div>
      )}

      {canManage && (
        <div className="mb-4 flex flex-wrap gap-2">
          <button
            type="button"
            onClick={() => setTab("browse")}
            className={`rounded-xl px-4 py-2 text-sm font-medium ${
              activeTab === "browse"
                ? "bg-slate-900 text-white"
                : "border border-slate-300 bg-white text-slate-700"
            }`}
          >
            Browse catalog
          </button>
          <button
            type="button"
            onClick={() => setTab("manage")}
            className={`rounded-xl px-4 py-2 text-sm font-medium ${
              activeTab === "manage"
                ? "bg-slate-900 text-white"
                : "border border-slate-300 bg-white text-slate-700"
            }`}
          >
            Manage products
          </button>
          <button
            type="button"
            onClick={openCreate}
            className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500"
          >
            Add product
          </button>
        </div>
      )}

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}
      {message && <p className="mb-3 text-sm text-emerald-700">{message}</p>}

      {activeTab === "manage" && (
        <div className="mb-6 flex flex-wrap gap-3">
          <SmartSearchInput
            value={search}
            onChange={setSearch}
            placeholder="Search products…"
            types="product,category"
            className="min-w-[220px] flex-1"
          />
          <select
            value={sort}
            onChange={(e) => setSort(e.target.value)}
            aria-label="Sort products"
            className="rounded-xl border border-slate-300 px-4 py-2"
          >
            {[...MARKETPLACE_SORTS].sort((a, b) => (a.value === "Newest" ? -1 : b.value === "Newest" ? 1 : 0)).map((s) => (
              <option key={s.value} value={s.value}>
                Sort: {s.label}
              </option>
            ))}
          </select>
        </div>
      )}

      {canManage && activeTab === "manage" && (
        <form
          onSubmit={handleSave}
          className="mb-8 grid gap-4 rounded-xl border border-slate-200 bg-white p-5 shadow-sm md:grid-cols-2"
        >
          <h3 className="md:col-span-2 text-base font-semibold text-slate-900">
            {editingId ? "Edit product" : "New product"}
          </h3>
          <label className="text-sm text-slate-700">
            Name *
            <input
              name="name"
              required
              value={form.name}
              onChange={handleFormChange}
              className={inputClass}
            />
          </label>
          <label className="text-sm text-slate-700">
            SKU
            <input name="sku" value={form.sku} onChange={handleFormChange} className={inputClass} />
          </label>
          <label className="text-sm text-slate-700">
            Retail price (PKR) *
            <input
              name="price"
              type="number"
              min="0"
              step="0.01"
              required
              value={form.price}
              onChange={handleFormChange}
              className={inputClass}
            />
          </label>
          <label className="text-sm text-slate-700">
            Wholesale price (PKR)
            <input
              name="wholesalePrice"
              type="number"
              min="0"
              step="0.01"
              value={form.wholesalePrice}
              onChange={handleFormChange}
              className={inputClass}
            />
          </label>
          {!editingId && (
            <>
              <label className="text-sm text-slate-700">
                Initial quantity *
                <input
                  name="initialQuantity"
                  type="number"
                  min="1"
                  required
                  value={form.initialQuantity}
                  onChange={handleFormChange}
                  className={inputClass}
                />
              </label>
              <label className="text-sm text-slate-700">
                Current quantity
                <input
                  name="currentQuantity"
                  type="number"
                  min="0"
                  value={form.currentQuantity}
                  onChange={handleFormChange}
                  className={inputClass}
                />
              </label>
            </>
          )}
          <label className="text-sm text-slate-700">
            Unit of measure
            <select
              name="unitOfMeasure"
              value={form.unitOfMeasure}
              onChange={handleFormChange}
              className={inputClass}
            >
              <option value="">Select a unit…</option>
              {unitOptions.map((unit) => (
                <option key={unit} value={unit}>
                  {unit}
                </option>
              ))}
            </select>
          </label>
          {editingId && (
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="checkbox"
                name="isActive"
                checked={form.isActive}
                onChange={handleFormChange}
              />
              Listed / active
            </label>
          )}
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              name="isBestSeller"
              checked={form.isBestSeller}
              onChange={handleFormChange}
            />
            Mark as Best Seller
          </label>
          <label className="md:col-span-2 text-sm text-slate-700">
            Description
            <textarea
              name="description"
              rows={3}
              value={form.description}
              onChange={handleFormChange}
              className={inputClass}
            />
          </label>
          <label className="md:col-span-2 text-sm text-slate-700">
            Product images (select multiple)
            <input
              type="file"
              accept="image/png,image/jpeg,image/webp,.png,.jpg,.jpeg,.webp"
              multiple
              onChange={(e) => {
                const incoming = Array.from(e.target.files || []).filter((f) =>
                  f?.type?.startsWith("image/")
                );
                setPendingFiles((prev) => [...prev, ...incoming].slice(0, 8));
                e.target.value = "";
              }}
              className="mt-1 block w-full text-sm"
            />
            <span className="mt-1 block text-xs text-slate-500">
              Hold Ctrl/Cmd (or Shift) to choose several images at once. Max 8 per product.
            </span>
            {pendingFiles.length > 0 && (
              <div className="mt-2 space-y-2">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="text-xs text-slate-600">
                    {pendingFiles.length} file(s) ready to upload
                  </span>
                  <button
                    type="button"
                    onClick={() => setPendingFiles([])}
                    className="text-xs font-semibold text-slate-600 hover:underline"
                  >
                    Clear
                  </button>
                </div>
                <ul className="space-y-1">
                  {pendingFiles.map((file, index) => (
                    <li
                      key={`${file.name}-${index}`}
                      className="flex items-center justify-between gap-2 rounded-lg bg-slate-50 px-2 py-1 text-xs text-slate-700"
                    >
                      <span className="truncate">{file.name}</span>
                      <button
                        type="button"
                        className="shrink-0 font-semibold text-red-600 hover:underline"
                        onClick={() =>
                          setPendingFiles((prev) => prev.filter((_, i) => i !== index))
                        }
                      >
                        Remove
                      </button>
                    </li>
                  ))}
                </ul>
              </div>
            )}
          </label>
          <div className="md:col-span-2 flex flex-wrap gap-3">
            <button
              type="submit"
              disabled={saving}
              className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500 disabled:opacity-60"
            >
              {saving ? "Saving…" : editingId ? "Save changes" : "Save to my inventory"}
            </button>
            {editingId && (
              <button
                type="button"
                onClick={resetForm}
                className="rounded-xl border border-slate-300 px-4 py-2 text-sm text-slate-700"
              >
                Cancel edit
              </button>
            )}
          </div>
        </form>
      )}

      {activeTab === "browse" ? (
        <ProductCatalog
          onAddToCart={handleAddToCart}
          onViewCart={openCart}
          emptyMessage="No products listed yet. Vendors can add inventory from Manage products."
        />
      ) : loading ? (
        <p className="py-12 text-center text-slate-500">Loading marketplace…</p>
      ) : displayItems.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 py-12 text-center text-slate-500">
          No products in your inventory yet. Add your first product above.
        </div>
      ) : (
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {displayItems.map((item) => {
            const low = isLowStockItem(item);
            return (
              <article
                key={item.id}
                className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm"
              >
                <ProductGallery imageUrls={item.imageUrls} name={item.name} />
                <div className="p-4">
                  <div className="flex items-start justify-between gap-2">
                    <h3 className="font-semibold text-slate-900">{item.name}</h3>
                    <div className="flex shrink-0 flex-col items-end gap-1">
                      <ProductStatusBadge
                        status={item.status}
                        approvalStatus={item.approvalStatus}
                      />
                      {item.isBestSeller && <BestSellerBadge />}
                      {low && (
                        <span className="rounded-full border border-red-200 bg-red-50 px-2 py-0.5 text-[10px] font-bold uppercase text-red-700">
                          Low stock
                        </span>
                      )}
                    </div>
                  </div>
                  {item.sku && <p className="text-xs text-slate-400">SKU: {item.sku}</p>}
                  {item.vendorName && (
                    <p className="text-xs text-slate-500">Vendor: {item.vendorName}</p>
                  )}
                  {!item.isActive && item.status !== "Draft" && item.status !== "PendingApproval" && (
                    <p className="text-xs font-medium text-amber-700">Not listed publicly</p>
                  )}
                  {(item.status === "Draft" || item.status === "PendingApproval") && (
                    <p className="text-xs font-medium text-amber-700">
                      {item.status === "Draft"
                        ? "Draft — submit for approval to go live"
                        : "Awaiting admin approval"}
                    </p>
                  )}
                  <p className="mt-2 line-clamp-2 text-sm text-slate-600">{item.description}</p>
                  <div className="mt-3 flex items-center justify-between">
                    <div>
                      <span className="text-lg font-bold text-blue-900">
                        PKR {Number(item.price).toLocaleString()}
                      </span>
                      {item.wholesalePrice != null && (
                        <p className="text-xs text-slate-500">
                          Wholesale: PKR {Number(item.wholesalePrice).toLocaleString()}
                        </p>
                      )}
                    </div>
                    <span className="text-xs text-slate-500">
                      {formatQuantityWithUnit(item.currentQuantity, item.unitOfMeasure)} /{" "}
                      {item.initialQuantity} in stock
                    </span>
                  </div>

                  {canManage && activeTab === "manage" && (
                    <div className="mt-4 flex flex-wrap gap-2 border-t border-slate-100 pt-3">
                      <button
                        type="button"
                        onClick={() => setDetailItem(item)}
                        className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50"
                      >
                        Details
                      </button>
                      <button
                        type="button"
                        onClick={() => openEdit(item)}
                        className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50"
                      >
                        Edit
                      </button>
                      <button
                        type="button"
                        onClick={() => handleAdjust(item, 10)}
                        className="rounded-lg border border-emerald-300 px-3 py-1.5 text-xs font-medium text-emerald-800 hover:bg-emerald-50"
                      >
                        +10 stock
                      </button>
                      <button
                        type="button"
                        onClick={() => handleAdjust(item, -1)}
                        className="rounded-lg border border-amber-300 px-3 py-1.5 text-xs font-medium text-amber-800 hover:bg-amber-50"
                      >
                        −1 stock
                      </button>
                      <button
                        type="button"
                        onClick={() => handleDelete(item)}
                        className="rounded-lg border border-red-300 px-3 py-1.5 text-xs font-medium text-red-700 hover:bg-red-50"
                      >
                        Remove
                      </button>
                    </div>
                  )}
                </div>
              </article>
            );
          })}
        </div>
      )}

      {detailItem && (
        <ProductDetailModal
          item={detailItem}
          canAddToCart={false}
          footerNote="Preview of how buyers see this product."
          onClose={() => setDetailItem(null)}
        />
      )}
    </>
  );
}
