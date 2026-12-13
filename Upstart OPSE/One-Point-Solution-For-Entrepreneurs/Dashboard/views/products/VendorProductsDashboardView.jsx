import React, { useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import ProductStatusBadge from "../../components/products/ProductStatusBadge";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  fetchVendorDashboardActivity,
  fetchVendorDashboardAnalytics,
  fetchVendorDashboardSummary,
} from "../../../src/api/vendorProductsApi";

function formatMoney(value) {
  const n = Number(value) || 0;
  return `PKR ${n.toLocaleString(undefined, { maximumFractionDigits: 0 })}`;
}

function formatDate(value) {
  if (!value) return "—";
  try {
    return new Date(value).toLocaleString();
  } catch {
    return String(value);
  }
}

function SummaryCard({ label, value, accent = "slate" }) {
  const accents = {
    slate: "border-slate-200 bg-white",
    blue: "border-blue-200 bg-blue-50",
    emerald: "border-emerald-200 bg-emerald-50",
    amber: "border-amber-200 bg-amber-50",
    red: "border-red-200 bg-red-50",
    orange: "border-orange-200 bg-orange-50",
    sky: "border-sky-200 bg-sky-50",
  };
  return (
    <div className={`rounded-xl border p-4 shadow-sm ${accents[accent] || accents.slate}`}>
      <p className="text-xs font-medium uppercase tracking-wide text-slate-500">{label}</p>
      <p className="mt-2 text-2xl font-bold text-slate-900">{value}</p>
    </div>
  );
}

function ActivitySection({ title, children }) {
  return (
    <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
      <h3 className="mb-3 text-base font-semibold text-slate-900">{title}</h3>
      {children}
    </section>
  );
}

function ProductMiniList({ items, emptyLabel, onOpen }) {
  if (!items?.length) {
    return <p className="text-sm text-slate-500">{emptyLabel}</p>;
  }
  return (
    <ul className="divide-y divide-slate-100">
      {items.slice(0, 5).map((item) => (
        <li key={item.id} className="flex items-center justify-between gap-3 py-2.5">
          <div className="min-w-0">
            <button
              type="button"
              onClick={() => onOpen?.(item.id)}
              className="truncate text-left text-sm font-medium text-blue-700 hover:underline"
            >
              {item.name}
            </button>
            <p className="text-xs text-slate-500">
              {item.sku || "No SKU"} · {formatDate(item.updatedAt || item.createdAt)}
            </p>
          </div>
          <ProductStatusBadge status={item.status} />
        </li>
      ))}
    </ul>
  );
}

export default function VendorProductsDashboardView({ auth, onNavigate }) {
  const [summary, setSummary] = useState(null);
  const [activity, setActivity] = useState(null);
  const [analytics, setAnalytics] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let cancelled = false;
    (async () => {
      setLoading(true);
      setError("");
      try {
        const [sum, act, analyticsPayload] = await Promise.all([
          fetchVendorDashboardSummary(),
          fetchVendorDashboardActivity(),
          fetchVendorDashboardAnalytics().catch(() => null),
        ]);
        if (!cancelled) {
          setSummary(sum);
          setActivity(act);
          setAnalytics(analyticsPayload);
        }
      } catch (err) {
        if (!cancelled) {
          setError(getApiErrorMessage(err, "Unable to load products dashboard."));
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [auth?.userId]);

  const openProduct = (productId) => {
    onNavigate?.(`/products/detail?productId=${productId}`);
  };

  return (
    <>
      <PageHeader
        title="Products Console"
        icon="📦"
        subtitle="Overview of your catalog, stock health, and recent activity."
      />

      <div className="mb-6 flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => onNavigate?.("/products/manage")}
          className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500"
        >
          Manage products
        </button>
        <button
          type="button"
          onClick={() => onNavigate?.("/products/new")}
          className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-800 hover:bg-slate-50"
        >
          Add product
        </button>
        <button
          type="button"
          onClick={() => onNavigate?.("/products/inventory")}
          className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-800 hover:bg-slate-50"
        >
          Inventory
        </button>
      </div>

      {error && <p className="mb-4 text-sm text-red-600">{error}</p>}

      {loading ? (
        <div className="rounded-xl bg-white p-8 text-center text-slate-500 shadow-md">
          Loading dashboard…
        </div>
      ) : (
        <>
          <div className="mb-8 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <SummaryCard label="Total products" value={summary?.totalProducts ?? 0} accent="blue" />
            <SummaryCard label="Active" value={summary?.activeProducts ?? 0} accent="emerald" />
            <SummaryCard label="Draft" value={summary?.draftProducts ?? 0} accent="slate" />
            <SummaryCard
              label="Pending approval"
              value={summary?.pendingApproval ?? 0}
              accent="amber"
            />
            <SummaryCard label="Rejected" value={summary?.rejectedProducts ?? 0} accent="red" />
            <SummaryCard label="Out of stock" value={summary?.outOfStock ?? 0} accent="orange" />
            <SummaryCard label="Low stock" value={summary?.lowStock ?? 0} accent="amber" />
            <SummaryCard
              label="Inventory value"
              value={formatMoney(summary?.totalInventoryValue)}
              accent="sky"
            />
          </div>

          <div className="grid gap-4 lg:grid-cols-2">
            <ActivitySection title="Recently created">
              <ProductMiniList
                items={activity?.recentlyCreated}
                emptyLabel="No recent products."
                onOpen={openProduct}
              />
            </ActivitySection>
            <ActivitySection title="Recently updated">
              <ProductMiniList
                items={activity?.recentlyUpdated}
                emptyLabel="No recent updates."
                onOpen={openProduct}
              />
            </ActivitySection>
            <ActivitySection title="Awaiting approval">
              <ProductMiniList
                items={activity?.awaitingApproval}
                emptyLabel="Nothing awaiting approval."
                onOpen={openProduct}
              />
            </ActivitySection>
            <ActivitySection title="Recent inventory changes">
              {!activity?.recentInventoryChanges?.length ? (
                <p className="text-sm text-slate-500">No inventory movements yet.</p>
              ) : (
                <ul className="divide-y divide-slate-100">
                  {activity.recentInventoryChanges.slice(0, 5).map((m) => (
                    <li key={m.id} className="py-2.5 text-sm">
                      <div className="flex justify-between gap-2">
                        <span className="font-medium text-slate-900">
                          {m.productName || `Product #${m.productId}`}
                        </span>
                        <span className="text-xs text-slate-500">{formatDate(m.createdAt)}</span>
                      </div>
                      <p className="text-xs text-slate-600">
                        {m.transactionType}: {m.previousQuantity} → {m.newQuantity}
                        {m.reason ? ` · ${m.reason}` : ""}
                      </p>
                    </li>
                  ))}
                </ul>
              )}
            </ActivitySection>
            <ActivitySection title="Status distribution">
              {!analytics?.statusDistribution?.length ? (
                <p className="text-sm text-slate-500">No status data yet.</p>
              ) : (
                <ul className="space-y-2">
                  {analytics.statusDistribution.map((row) => (
                    <li key={row.status} className="flex items-center justify-between text-sm">
                      <ProductStatusBadge status={row.status} />
                      <span className="font-semibold text-slate-800">{row.count}</span>
                    </li>
                  ))}
                </ul>
              )}
            </ActivitySection>
            <ActivitySection title="Best sellers">
              {!analytics?.bestSellers?.length ? (
                <p className="text-sm text-slate-500">No order sales linked to products yet.</p>
              ) : (
                <ul className="divide-y divide-slate-100">
                  {analytics.bestSellers.map((row) => (
                    <li key={row.productId} className="flex justify-between gap-3 py-2 text-sm">
                      <button
                        type="button"
                        className="truncate text-left font-medium text-blue-700 hover:underline"
                        onClick={() => openProduct(row.productId)}
                      >
                        {row.productName}
                      </button>
                      <span className="shrink-0 text-slate-600">
                        {row.unitsSold} sold · {formatMoney(row.revenue)}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
            </ActivitySection>
          </div>
        </>
      )}
    </>
  );
}
