import React, { useEffect, useState } from "react";
import PageHeader from "../components/common/PageHeader";
import StatCardGrid from "../components/common/StatCardGrid";
import ActionCardGrid from "../components/common/ActionCardGrid";
import AdminDashboardHomeView from "./AdminDashboardHomeView";
import ProductStatusBadge from "../components/products/ProductStatusBadge";
import { getDashboardHero, getStatCards, getActionCards } from "../constants/dashboardContent";
import { isAdminRole, normalizeRole, ROLES } from "../constants/roles";
import { getApiErrorMessage } from "../../src/api/authApi";
import { fetchVendorProducts } from "../../src/api/vendorProductsApi";
import { resolveMediaUrl } from "../../src/utils/profileUtils";

function VendorMyProducts({ onNavigate }) {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let cancelled = false;
    (async () => {
      setLoading(true);
      setError("");
      try {
        const result = await fetchVendorProducts({
          page: 1,
          pageSize: 8,
          sortBy: "created",
          sortDir: "desc",
        });
        if (!cancelled) {
          setItems(result.items || []);
        }
      } catch (err) {
        if (!cancelled) {
          setItems([]);
          setError(getApiErrorMessage(err, "Unable to load your products."));
        }
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <section className="mt-8 rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-semibold text-slate-900">My products</h2>
          <p className="text-sm text-slate-500">
            Drafts, pending approvals, and live listings from your catalog.
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <button
            type="button"
            onClick={() => onNavigate?.("/products/manage")}
            className="rounded-xl border border-slate-300 px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            View all
          </button>
          <button
            type="button"
            onClick={() => onNavigate?.("/products/new")}
            className="rounded-xl bg-blue-600 px-3 py-2 text-sm font-semibold text-white hover:bg-blue-500"
          >
            Add product
          </button>
        </div>
      </div>

      {loading ? (
        <p className="py-6 text-sm text-slate-500">Loading your products…</p>
      ) : error ? (
        <p className="py-6 text-sm text-red-600">{error}</p>
      ) : items.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 py-8 text-center">
          <p className="text-sm text-slate-500">
            No products yet. Create a product to see it here — even as a draft before it goes live.
          </p>
          <button
            type="button"
            onClick={() => onNavigate?.("/products/new")}
            className="mt-3 text-sm font-semibold text-blue-700 hover:underline"
          >
            Create your first product
          </button>
        </div>
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          {items.map((item) => {
            const thumb = resolveMediaUrl(
              item.imageUrls?.[0] || item.images?.[0]?.imageUrl || item.featuredImageUrl
            );
            return (
              <li key={item.id}>
                <button
                  type="button"
                  onClick={() => onNavigate?.(`/products/detail?productId=${item.id}`)}
                  className="flex h-full w-full flex-col overflow-hidden rounded-xl border border-slate-200 text-left transition hover:border-blue-300 hover:shadow-sm"
                >
                  {thumb ? (
                    <img src={thumb} alt="" className="h-28 w-full object-cover" />
                  ) : (
                    <div className="flex h-28 items-center justify-center bg-slate-100 text-xs text-slate-400">
                      No image
                    </div>
                  )}
                  <div className="flex flex-1 flex-col gap-2 p-3">
                    <p className="line-clamp-2 text-sm font-semibold text-slate-900">{item.name}</p>
                    <div className="mt-auto flex flex-wrap items-center justify-between gap-2">
                      <span className="text-sm font-bold text-blue-900">
                        PKR {Number(item.price ?? 0).toLocaleString()}
                      </span>
                      <ProductStatusBadge
                        status={item.status}
                        approvalStatus={item.approvalStatus}
                      />
                    </div>
                  </div>
                </button>
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}

export default function DashboardHomeView({ auth, stats, onNavigate }) {
  if (isAdminRole(auth.role, auth.isSuperAdmin)) {
    return <AdminDashboardHomeView auth={auth} stats={stats} onNavigate={onNavigate} />;
  }

  const hero = getDashboardHero(auth.role, auth.isSuperAdmin);
  const statCards = getStatCards(auth.role, auth.isSuperAdmin, stats);
  const actionCards = getActionCards(auth.role);
  const isVendor = normalizeRole(auth.role) === ROLES.VENDOR;

  return (
    <>
      <PageHeader title={hero.title} icon="📊" subtitle={hero.intro} />
      <StatCardGrid cards={statCards} />
      <ActionCardGrid items={actionCards} onNavigate={onNavigate} />
      {isVendor && <VendorMyProducts onNavigate={onNavigate} />}
    </>
  );
}
