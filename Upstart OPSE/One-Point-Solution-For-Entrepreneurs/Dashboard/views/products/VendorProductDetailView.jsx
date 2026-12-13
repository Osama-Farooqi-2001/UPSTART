import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import ConfirmDialog from "../../components/products/ConfirmDialog";
import ProductStatusBadge from "../../components/products/ProductStatusBadge";
import { PERMISSIONS } from "../../constants/permissions";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  activateVendorProduct,
  adjustVendorInventory,
  archiveVendorProduct,
  deactivateVendorProduct,
  duplicateVendorProduct,
  fetchInventoryMovements,
  fetchVendorProduct,
  publishVendorProduct,
  submitVendorProduct,
} from "../../../src/api/vendorProductsApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";

function formatMoney(value, currency = "PKR") {
  if (value == null || value === "") return "—";
  return `${currency} ${Number(value).toLocaleString(undefined, {
    minimumFractionDigits: 0,
    maximumFractionDigits: 2,
  })}`;
}

function formatDate(value) {
  if (!value) return "—";
  try {
    return new Date(value).toLocaleString();
  } catch {
    return String(value);
  }
}

function Section({ title, children }) {
  return (
    <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
      <h3 className="mb-3 text-base font-semibold text-slate-900">{title}</h3>
      {children}
    </section>
  );
}

function Field({ label, children }) {
  return (
    <div>
      <dt className="text-xs font-medium uppercase tracking-wide text-slate-500">{label}</dt>
      <dd className="mt-0.5 text-sm text-slate-900">{children ?? "—"}</dd>
    </div>
  );
}

export default function VendorProductDetailView({
  auth,
  viewParams = {},
  onNavigate,
  navigateToView,
}) {
  const canManage = Boolean(auth?.hasPermission?.(PERMISSIONS.MARKETPLACE_MANAGE));
  const productId = viewParams.productId ? Number(viewParams.productId) : null;

  const [product, setProduct] = useState(null);
  const [movements, setMovements] = useState([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [confirm, setConfirm] = useState(null);
  const [adjustOpen, setAdjustOpen] = useState(false);
  const [adjustForm, setAdjustForm] = useState({
    movementType: "Add",
    quantity: "1",
    reason: "",
    notes: "",
  });

  const load = useCallback(async () => {
    if (!productId) {
      setError("Missing product id.");
      setLoading(false);
      return;
    }
    setLoading(true);
    setError("");
    try {
      const [row, mov] = await Promise.all([
        fetchVendorProduct(productId),
        fetchInventoryMovements({ productId, page: 1, pageSize: 50 }),
      ]);
      setProduct(row);
      setMovements(mov.items);
    } catch (err) {
      setProduct(null);
      setMovements([]);
      setError(getApiErrorMessage(err, "Unable to load product."));
    } finally {
      setLoading(false);
    }
  }, [productId]);

  useEffect(() => {
    load();
  }, [load]);

  const run = async (fn, okMsg) => {
    setBusy(true);
    setError("");
    setMessage("");
    try {
      await fn();
      setMessage(okMsg);
      setConfirm(null);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Action failed."));
      setConfirm(null);
    } finally {
      setBusy(false);
    }
  };

  const submitAdjust = async (e) => {
    e.preventDefault();
    if (!product) return;
    setBusy(true);
    setError("");
    try {
      await adjustVendorInventory({
        productId: product.id,
        movementType: adjustForm.movementType,
        quantity: Number(adjustForm.quantity) || 0,
        reason: adjustForm.reason.trim() || undefined,
        notes: adjustForm.notes.trim() || undefined,
        rowVersion: product.rowVersion || undefined,
      });
      setMessage("Inventory adjusted.");
      setAdjustOpen(false);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to adjust stock."));
    } finally {
      setBusy(false);
    }
  };

  if (!canManage) {
    return (
      <>
        <PageHeader title="Access Denied" icon="🔒" subtitle="Product detail requires marketplace:manage." />
        <div className="max-w-xl rounded-xl bg-white p-8 shadow-md">
          <p className="text-slate-600">Your role cannot view managed product details.</p>
        </div>
      </>
    );
  }

  if (loading) {
    return (
      <>
        <PageHeader title="Product Detail" icon="🔎" />
        <div className="rounded-xl bg-white p-8 text-center text-slate-500 shadow-md">
          Loading…
        </div>
      </>
    );
  }

  if (!product) {
    return (
      <>
        <PageHeader title="Product Detail" icon="🔎" />
        <p className="text-sm text-red-600">{error || "Product not found."}</p>
        <button
          type="button"
          onClick={() => onNavigate?.("/products/manage")}
          className="mt-4 rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white"
        >
          Back to list
        </button>
      </>
    );
  }

  return (
    <>
      <PageHeader
        title={product.name}
        icon="🔎"
        subtitle={`SKU ${product.sku || "—"} · ${product.vendorName || "Your catalog"}`}
      />

      <div className="mb-4 flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => navigateToView?.("products-form", { productId: product.id })}
          className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500"
        >
          Edit
        </button>
        <button
          type="button"
          disabled={busy}
          onClick={() =>
            run(async () => {
              const copy = await duplicateVendorProduct(product.id);
              if (copy?.id) navigateToView?.("products-form", { productId: copy.id });
            }, "Duplicated.")
          }
          className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium text-slate-800"
        >
          Duplicate
        </button>
        <button
          type="button"
          onClick={() => setAdjustOpen(true)}
          className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium text-slate-800"
        >
          Adjust stock
        </button>
        {(product.status === "Draft" || product.status === "Rejected") && (
          <button
            type="button"
            disabled={busy}
            onClick={() =>
              run(() => submitVendorProduct(product.id), "Submitted for approval.")
            }
            className="rounded-xl bg-amber-600 px-4 py-2 text-sm font-semibold text-white"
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
            onClick={() => run(() => publishVendorProduct(product.id), "Published.")}
            className="rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white"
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
                run(
                  () => activateVendorProduct(product.id),
                  "Product activated — now visible in marketplace."
                )
              }
              className="rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-500 disabled:opacity-50"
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
                  run(
                    () => deactivateVendorProduct(product.id),
                    "Product deactivated — hidden from marketplace."
                  ),
              })
            }
            className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium text-slate-800 disabled:opacity-50"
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
              onConfirm: () => run(() => archiveVendorProduct(product.id), "Archived."),
            })
          }
          className="rounded-xl border border-orange-300 px-4 py-2 text-sm font-medium text-orange-800"
        >
          Archive
        </button>
        <button
          type="button"
          onClick={() => onNavigate?.("/products/manage")}
          className="rounded-xl border border-slate-300 px-4 py-2 text-sm text-slate-700"
        >
          Back
        </button>
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}
      {message && <p className="mb-3 text-sm text-emerald-700">{message}</p>}

      <div className="mb-4 flex flex-wrap gap-2">
        <ProductStatusBadge status={product.status} />
        <ProductStatusBadge status={product.isActive ? "Active" : "Inactive"} />
        <ProductStatusBadge kind="approval" approvalStatus={product.approvalStatus} />
        {product.isLowStock && (
          <span className="rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-medium text-amber-800">
            Low stock
          </span>
        )}
      </div>

      {product.rejectionReason && (
        <p className="mb-4 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          Rejection reason: {product.rejectionReason}
        </p>
      )}

      <div className="grid gap-4 lg:grid-cols-2">
        <Section title="Images">
          {product.images?.length ? (
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
              {product.images.map((img) => {
                const src = resolveMediaUrl(img.imageUrl);
                return (
                  <div key={img.id} className="relative">
                    {src ? (
                      <img
                        src={src}
                        alt={img.altText || product.name}
                        className="h-28 w-full rounded-lg object-cover"
                      />
                    ) : (
                      <div className="flex h-28 items-center justify-center rounded-lg bg-slate-100 text-xs text-slate-400">
                        No image
                      </div>
                    )}
                    {img.isFeatured && (
                      <span className="absolute left-1 top-1 rounded bg-blue-600 px-1.5 py-0.5 text-[10px] font-semibold text-white">
                        Featured
                      </span>
                    )}
                  </div>
                );
              })}
            </div>
          ) : (
            <p className="text-sm text-slate-500">No images.</p>
          )}
        </Section>

        <Section title="Basics">
          <dl className="grid grid-cols-2 gap-3">
            <Field label="Name">{product.name}</Field>
            <Field label="Slug">{product.slug || "—"}</Field>
            <Field label="Category">{product.categoryName || "—"}</Field>
            <Field label="Subcategory">{product.subcategoryName || "—"}</Field>
            <Field label="Brand">{product.brandName || "—"}</Field>
            <Field label="Type">{product.productType}</Field>
            <Field label="Barcode">{product.barcode || "—"}</Field>
            <Field label="Tags">{product.tags || "—"}</Field>
            <Field label="Created">{formatDate(product.createdAt)}</Field>
            <Field label="Updated">{formatDate(product.updatedAt)}</Field>
            <Field label="Published">{formatDate(product.publishedAt)}</Field>
          </dl>
          {product.shortDescription && (
            <p className="mt-3 text-sm text-slate-700">{product.shortDescription}</p>
          )}
          {product.description && (
            <p className="mt-2 whitespace-pre-wrap text-sm text-slate-600">{product.description}</p>
          )}
        </Section>

        <Section title="Pricing">
          <dl className="grid grid-cols-2 gap-3">
            <Field label="Retail">{formatMoney(product.price, product.currency)}</Field>
            <Field label="Sale">{formatMoney(product.salePrice, product.currency)}</Field>
            <Field label="Cost (private)">{formatMoney(product.costPrice, product.currency)}</Field>
            <Field label="Wholesale">{formatMoney(product.wholesalePrice, product.currency)}</Field>
            <Field label="Discount %">
              {product.discountPercent != null ? `${product.discountPercent}%` : "—"}
            </Field>
            <Field label="Tax rate">
              {product.taxRate != null ? `${product.taxRate}%` : "—"}
            </Field>
          </dl>
        </Section>

        <Section title="Inventory">
          <dl className="grid grid-cols-2 gap-3">
            <Field label="Current">{product.currentQuantity}</Field>
            <Field label="Available">{product.availableQuantity}</Field>
            <Field label="Reserved">{product.reservedQuantity}</Field>
            <Field label="Initial">{product.initialQuantity}</Field>
            <Field label="Threshold">{product.stockThreshold}</Field>
            <Field label="Unit">{product.unitOfMeasure || "—"}</Field>
            <Field label="Manage stock">{product.manageStock ? "Yes" : "No"}</Field>
            <Field label="Backorders">{product.allowBackorders ? "Yes" : "No"}</Field>
            <Field label="Best seller">{product.isBestSeller ? "Yes" : "No"}</Field>
          </dl>
        </Section>

        <Section title="Shipping">
          <dl className="grid grid-cols-2 gap-3">
            <Field label="Weight">
              {product.weight != null
                ? `${product.weight} ${product.weightUnit || ""}`.trim()
                : "—"}
            </Field>
            <Field label="Dimensions">
              {[product.length, product.width, product.height].some((v) => v != null)
                ? `${product.length ?? "—"} × ${product.width ?? "—"} × ${product.height ?? "—"} ${product.dimensionUnit || ""}`
                : "—"}
            </Field>
            <Field label="Required">{product.shippingRequired ? "Yes" : "No"}</Field>
            <Field label="Free shipping">{product.freeShipping ? "Yes" : "No"}</Field>
            <Field label="Class">{product.shippingClass || "—"}</Field>
            <Field label="Processing days">
              {product.processingTimeDays != null ? product.processingTimeDays : "—"}
            </Field>
          </dl>
        </Section>

        <Section title="SEO & Specs">
          <dl className="grid gap-3">
            <Field label="SEO title">{product.seoTitle || "—"}</Field>
            <Field label="SEO description">{product.seoDescription || "—"}</Field>
            <Field label="Keywords">{product.seoKeywords || "—"}</Field>
            <Field label="Canonical">{product.canonicalUrl || "—"}</Field>
            <Field label="Specifications">
              {product.specificationsJson ? (
                <pre className="mt-1 overflow-x-auto rounded-lg bg-slate-50 p-2 text-xs">
                  {product.specificationsJson}
                </pre>
              ) : (
                "—"
              )}
            </Field>
          </dl>
        </Section>

        <Section title="Variants">
          {!product.variants?.length ? (
            <p className="text-sm text-slate-500">No variants.</p>
          ) : (
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-slate-200 text-left text-slate-600">
                  <th className="py-2">Name</th>
                  <th className="py-2">SKU</th>
                  <th className="py-2">Price</th>
                  <th className="py-2">Qty</th>
                  <th className="py-2">Active</th>
                </tr>
              </thead>
              <tbody>
                {product.variants.map((v) => (
                  <tr key={v.id} className="border-b border-slate-100">
                    <td className="py-2">{v.name}</td>
                    <td className="py-2">{v.sku || "—"}</td>
                    <td className="py-2">{formatMoney(v.salePrice ?? v.price, product.currency)}</td>
                    <td className="py-2">{v.quantity}</td>
                    <td className="py-2">{v.isActive ? "Yes" : "No"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </Section>

        <Section title="Approval history">
          {!product.approvalHistory?.length ? (
            <p className="text-sm text-slate-500">No approval events.</p>
          ) : (
            <ul className="space-y-2 text-sm">
              {product.approvalHistory.map((h) => (
                <li key={h.id} className="rounded-lg bg-slate-50 px-3 py-2">
                  <div className="flex justify-between gap-2">
                    <span className="font-medium">
                      {h.fromStatus || "—"} → {h.toStatus}
                    </span>
                    <span className="text-xs text-slate-500">{formatDate(h.createdAt)}</span>
                  </div>
                  {h.reason && <p className="text-xs text-slate-600">{h.reason}</p>}
                </li>
              ))}
            </ul>
          )}
        </Section>

        <Section title="Activity">
          {!product.activityLogs?.length ? (
            <p className="text-sm text-slate-500">No activity yet.</p>
          ) : (
            <ul className="space-y-2 text-sm">
              {product.activityLogs.map((a) => (
                <li key={a.id} className="rounded-lg bg-slate-50 px-3 py-2">
                  <div className="flex justify-between gap-2">
                    <span className="font-medium">{a.action}</span>
                    <span className="text-xs text-slate-500">{formatDate(a.createdAt)}</span>
                  </div>
                  {a.summary && <p className="text-xs text-slate-600">{a.summary}</p>}
                </li>
              ))}
            </ul>
          )}
        </Section>

        <Section title="Inventory movements">
          {!movements.length ? (
            <p className="text-sm text-slate-500">No movements on this product.</p>
          ) : (
            <ul className="space-y-2 text-sm">
              {movements.map((m) => (
                <li key={m.id} className="rounded-lg bg-slate-50 px-3 py-2">
                  <div className="flex justify-between gap-2">
                    <span className="font-medium">
                      {m.transactionType}: {m.previousQuantity} → {m.newQuantity}
                    </span>
                    <span className="text-xs text-slate-500">{formatDate(m.createdAt)}</span>
                  </div>
                  {(m.reason || m.notes) && (
                    <p className="text-xs text-slate-600">
                      {[m.reason, m.notes].filter(Boolean).join(" · ")}
                    </p>
                  )}
                </li>
              ))}
            </ul>
          )}
        </Section>
      </div>

      {adjustOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
          <form
            onSubmit={submitAdjust}
            className="w-full max-w-md rounded-xl bg-white p-6 shadow-xl"
          >
            <h3 className="text-lg font-semibold text-slate-900">Adjust stock</h3>
            <p className="mt-1 text-sm text-slate-600">
              Current: {product.currentQuantity} (available {product.availableQuantity})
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
                <option value="Add">Add</option>
                <option value="Remove">Remove</option>
                <option value="Correct">Correct</option>
                <option value="Return">Return</option>
              </select>
            </label>
            <label className="mt-3 block text-sm font-medium text-slate-700">
              Quantity
              <input
                type="number"
                min="0"
                required
                value={adjustForm.quantity}
                onChange={(e) =>
                  setAdjustForm((f) => ({ ...f, quantity: e.target.value }))
                }
                className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
              />
            </label>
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
            <div className="mt-5 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setAdjustOpen(false)}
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
