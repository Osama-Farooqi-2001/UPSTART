import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import {
  MARKETPLACE_SORTS,
  browseMarketplace,
  fetchMarketplaceCategories,
} from "../../api/marketplaceApi";
import { getApiErrorMessage } from "../../api/authApi";
import { formatPricePerUnit } from "../../constants/productUnits";
import { resolveMediaUrl } from "../../utils/profileUtils";
import ProductDetailModal, { BestSellerBadge, describeStock } from "./ProductDetailModal";
import SmartSearchInput from "../../../Dashboard/components/search/SmartSearchInput";

const PAGE_SIZE = 24;
const SEARCH_DEBOUNCE_MS = 300;

const stockTone = {
  ok: "text-emerald-700",
  low: "text-amber-700",
  out: "text-red-600",
};

function ProductCard({ item, onOpen, onQuickAdd, canAddToCart, busy }) {
  const cover = resolveMediaUrl(item.images?.[0]?.imageUrl ?? item.imageUrls?.[0]);
  const stock = describeStock(item);
  const hasSale = item.effectivePrice < item.price;
  const currency = item.currency || "PKR";

  return (
    <article className="group flex flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm transition hover:border-slate-300 hover:shadow-md">
      <button
        type="button"
        onClick={() => onOpen(item)}
        className="relative block aspect-[4/3] w-full overflow-hidden bg-slate-100 text-left focus:outline-none focus:ring-2 focus:ring-blue-300"
        aria-label={`View details for ${item.name}`}
      >
        {cover ? (
          <img
            src={cover}
            alt={item.name}
            loading="lazy"
            className="h-full w-full object-cover transition duration-300 group-hover:scale-105"
          />
        ) : (
          <span className="flex h-full items-center justify-center text-sm text-slate-400">
            No image
          </span>
        )}
        {item.isBestSeller && <BestSellerBadge className="absolute left-2 top-2 shadow-sm" />}
        {!item.inStock && (
          <span className="absolute inset-x-0 bottom-0 bg-slate-900/70 py-1 text-center text-xs font-semibold text-white">
            Out of stock
          </span>
        )}
      </button>

      <div className="flex flex-1 flex-col p-4">
        {item.categoryName && (
          <span className="mb-1 w-fit rounded bg-blue-50 px-2 py-0.5 text-[10px] font-bold uppercase tracking-wide text-blue-700">
            {item.categoryName}
          </span>
        )}
        <button
          type="button"
          onClick={() => onOpen(item)}
          className="text-left text-base font-semibold text-blue-950 hover:underline"
        >
          {item.name}
        </button>
        {item.vendorName && <p className="text-xs text-slate-500">by {item.vendorName}</p>}
        <p className="mt-2 line-clamp-2 text-sm text-slate-600">
          {item.shortDescription || item.description}
        </p>

        <div className="mt-3 flex items-end justify-between gap-2">
          <div>
            <p className="text-lg font-bold text-blue-900">
              {formatPricePerUnit(item.effectivePrice, item.unitOfMeasure, currency)}
            </p>
            {hasSale && (
              <p className="text-xs text-slate-400 line-through">
                {currency} {Number(item.price).toLocaleString()}
              </p>
            )}
          </div>
          <span className={`text-right text-xs font-medium ${stockTone[stock.tone]}`}>
            {stock.label}
          </span>
        </div>

        <div className="mt-4 flex gap-2 border-t border-slate-100 pt-3">
          <button
            type="button"
            onClick={() => onOpen(item)}
            className="flex-1 rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
          >
            View details
          </button>
          {canAddToCart && (
            <button
              type="button"
              disabled={busy || stock.max <= 0}
              onClick={() => onQuickAdd(item)}
              className="flex-1 rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-blue-500 disabled:cursor-not-allowed disabled:bg-slate-300"
            >
              {stock.max <= 0 ? "Out of Stock" : busy ? "Adding…" : "Add to Cart"}
            </button>
          )}
        </div>
      </div>
    </article>
  );
}

/**
 * Backend-driven product catalog: products from every vendor, with search (name, title, keywords,
 * categories), category filter and sort (Most relevant, Best sellers, Newest, Oldest, price).
 *
 * `onAddToCart(item, quantity)` performs the add (or redirects guests to sign in) and may throw.
 */
export default function ProductCatalog({
  onAddToCart,
  onViewCart,
  canAddToCart = true,
  footerNote = "",
  emptyMessage = "No products have been listed yet. Check back soon.",
}) {
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const [categoryId, setCategoryId] = useState(null);
  const [sort, setSort] = useState("MostRelevant");
  const [categories, setCategories] = useState([]);
  const [items, setItems] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState("");
  const [selected, setSelected] = useState(null);
  const [quickBusyId, setQuickBusyId] = useState(null);
  const [notice, setNotice] = useState("");
  const requestId = useRef(0);

  useEffect(() => {
    const t = setTimeout(() => {
      setSearch(searchInput.trim());
      setPage(1);
    }, SEARCH_DEBOUNCE_MS);
    return () => clearTimeout(t);
  }, [searchInput]);

  useEffect(() => {
    let cancelled = false;
    fetchMarketplaceCategories()
      .then((rows) => {
        if (!cancelled) setCategories(rows);
      })
      .catch(() => {
        if (!cancelled) setCategories([]);
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const load = useCallback(async () => {
    const current = ++requestId.current;
    const append = page > 1;
    if (append) setLoadingMore(true);
    else setLoading(true);
    setError("");
    try {
      const result = await browseMarketplace({
        search,
        sort,
        categoryId: categoryId || undefined,
        page,
        pageSize: PAGE_SIZE,
      });
      if (current !== requestId.current) return;
      setItems((prev) => (append ? [...prev, ...result.items] : result.items));
      setTotalCount(result.totalCount);
    } catch (err) {
      if (current !== requestId.current) return;
      if (!append) setItems([]);
      setError(getApiErrorMessage(err, "Unable to load marketplace products."));
    } finally {
      if (current === requestId.current) {
        setLoading(false);
        setLoadingMore(false);
      }
    }
  }, [search, sort, categoryId, page]);

  useEffect(() => {
    load();
  }, [load]);

  const topLevel = useMemo(() => {
    const roots = categories.filter((c) => !c.parentId);
    return roots.length ? roots : categories;
  }, [categories]);

  const activeCategory = categories.find((c) => c.id === categoryId) ?? null;
  const activeRootId = activeCategory?.parentId ?? activeCategory?.id ?? null;
  const children = useMemo(
    () => (activeRootId ? categories.filter((c) => c.parentId === activeRootId) : []),
    [categories, activeRootId]
  );

  const chooseCategory = (id) => {
    setCategoryId(id);
    setPage(1);
  };

  const addToCart = async (item, quantity) => {
    await onAddToCart?.(item, quantity);
    setNotice(`"${item.name}" added to your cart.`);
  };

  const quickAdd = async (item) => {
    setQuickBusyId(item.id);
    setNotice("");
    setError("");
    try {
      await addToCart(item, 1);
    } catch (err) {
      setError(getApiErrorMessage(err, err?.message || "Unable to add to cart."));
    } finally {
      setQuickBusyId(null);
    }
  };

  const chip = (active) =>
    `shrink-0 rounded-full border px-4 py-1.5 text-xs font-semibold transition focus:outline-none ${
      active
        ? "border-blue-600 bg-blue-600 text-white shadow-sm"
        : "border-gray-200 bg-white text-gray-600 hover:border-gray-300"
    }`;

  return (
    <section className="w-full" aria-label="Marketplace products">
      <div className="mb-4 flex flex-col gap-3 sm:flex-row">
        <SmartSearchInput
          value={searchInput}
          onChange={setSearchInput}
          onSubmit={(q) => {
            setSearchInput(q);
            setSearch(q);
            setPage(1);
          }}
          onPickSuggestion={(item) => {
            const label = (item.label || item.Label || "").split(" — ")[0].trim();
            setSearchInput(label);
            setSearch(label);
            setPage(1);
          }}
          placeholder="Search by name, keyword or category…"
          aria-label="Search products"
          types="product,category"
          className="min-w-0 flex-1"
          inputClassName="w-full rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100"
        />
        <label className="flex items-center gap-2 text-sm text-slate-600">
          <span className="shrink-0">Sort</span>
          <select
            value={sort}
            onChange={(e) => {
              setSort(e.target.value);
              setPage(1);
            }}
            aria-label="Sort products"
            className="w-full rounded-xl border border-slate-300 bg-white px-3 py-2.5 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 sm:w-auto"
          >
            {MARKETPLACE_SORTS.map((s) => (
              <option key={s.value} value={s.value}>
                {s.label}
              </option>
            ))}
          </select>
        </label>
      </div>

      {topLevel.length > 0 && (
        <div className="mb-4 space-y-2 border-b border-gray-200 pb-4">
          <div className="-mx-2 flex items-center gap-2 overflow-x-auto px-2 pb-1">
            <button type="button" onClick={() => chooseCategory(null)} className={chip(!categoryId)}>
              All
            </button>
            {topLevel.map((c) => (
              <button
                key={c.id}
                type="button"
                onClick={() => chooseCategory(c.id)}
                className={chip(activeRootId === c.id)}
              >
                {c.name} <span className="opacity-70">({c.productCount})</span>
              </button>
            ))}
          </div>
          {children.length > 0 && (
            <div className="-mx-2 flex items-center gap-2 overflow-x-auto px-2 pb-1">
              <button
                type="button"
                onClick={() => chooseCategory(activeRootId)}
                className={chip(categoryId === activeRootId)}
              >
                All {categories.find((c) => c.id === activeRootId)?.name}
              </button>
              {children.map((c) => (
                <button
                  key={c.id}
                  type="button"
                  onClick={() => chooseCategory(c.id)}
                  className={chip(categoryId === c.id)}
                >
                  {c.name} <span className="opacity-70">({c.productCount})</span>
                </button>
              ))}
            </div>
          )}
        </div>
      )}

      {error && (
        <p className="mb-3 text-sm text-red-600" role="alert">
          {error}
        </p>
      )}
      {notice && (
        <p className="mb-3 flex flex-wrap items-center gap-2 text-sm text-emerald-700" role="status">
          {notice}
          {onViewCart && (
            <button type="button" onClick={onViewCart} className="font-semibold underline">
              View cart
            </button>
          )}
        </p>
      )}

      {loading ? (
        <p className="py-12 text-center text-slate-500">Loading products…</p>
      ) : items.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white py-12 text-center text-slate-500">
          {search || categoryId
            ? "No matching results found. Try different keywords or check your spelling."
            : emptyMessage}
        </div>
      ) : (
        <>
          <p className="mb-3 text-xs text-slate-500">
            Showing {items.length} of {totalCount} product{totalCount === 1 ? "" : "s"}
          </p>
          <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((item) => (
              <ProductCard
                key={item.id}
                item={item}
                onOpen={setSelected}
                onQuickAdd={quickAdd}
                canAddToCart={canAddToCart}
                busy={quickBusyId === item.id}
              />
            ))}
          </div>
          {items.length < totalCount && (
            <div className="mt-6 text-center">
              <button
                type="button"
                disabled={loadingMore}
                onClick={() => setPage((p) => p + 1)}
                className="rounded-xl border border-slate-300 bg-white px-5 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-60"
              >
                {loadingMore ? "Loading…" : "Load more"}
              </button>
            </div>
          )}
        </>
      )}

      {selected && (
        <ProductDetailModal
          item={selected}
          canAddToCart={canAddToCart}
          footerNote={footerNote}
          onClose={() => setSelected(null)}
          onAddToCart={addToCart}
          onViewCart={onViewCart}
        />
      )}
    </section>
  );
}
