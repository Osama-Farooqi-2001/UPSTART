import React, { useCallback, useEffect, useMemo, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import SmartSearchInput from "../../components/search/SmartSearchInput";
import { VIEW_KEYS } from "../../constants/views";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  discoverServicePackages,
  readCompareSelection,
  writeCompareSelection,
} from "../../../src/api/serviceDiscoveryApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";

const CATEGORIES = [
  { value: "all", label: "All Services" },
  { value: "Marketing", label: "Marketing Services" },
  { value: "Courier", label: "Courier Services" },
];

const MAX_COMPARE = 3;

function money(price, currency = "PKR") {
  return `${currency} ${Number(price || 0).toLocaleString(undefined, {
    maximumFractionDigits: 2,
  })}`;
}

export default function DiscoverServicesView({ navigateToView, onOpenProfile }) {
  const [serviceType, setServiceType] = useState("all");
  const [search, setSearch] = useState("");
  const [minPrice, setMinPrice] = useState("");
  const [maxPrice, setMaxPrice] = useState("");
  const [category, setCategory] = useState("");
  const [channel, setChannel] = useState("");
  const [coverage, setCoverage] = useState("");
  const [city, setCity] = useState("");
  const [sameDayOnly, setSameDayOnly] = useState(false);
  const [items, setItems] = useState([]);
  const [meta, setMeta] = useState({ categories: [], channels: [], coverageAreas: [], cities: [] });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [compare, setCompare] = useState(() => readCompareSelection());

  useEffect(() => {
    const sync = () => setCompare(readCompareSelection());
    window.addEventListener("upstart:compare-changed", sync);
    window.addEventListener("storage", sync);
    return () => {
      window.removeEventListener("upstart:compare-changed", sync);
      window.removeEventListener("storage", sync);
    };
  }, []);

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const result = await discoverServicePackages({
        serviceType: serviceType === "all" ? undefined : serviceType,
        search: search.trim() || undefined,
        minPrice: minPrice === "" ? undefined : Number(minPrice),
        maxPrice: maxPrice === "" ? undefined : Number(maxPrice),
        category: category || undefined,
        channel: channel || undefined,
        coverage: coverage || undefined,
        city: city || undefined,
        sameDayOnly: serviceType === "Courier" || serviceType === "all" ? sameDayOnly || undefined : undefined,
        take: 80,
      });
      setItems(result.items);
      setMeta({
        categories: result.categories,
        channels: result.channels,
        coverageAreas: result.coverageAreas,
        cities: result.cities,
      });
      if (result.noResultsMessage && result.items.length === 0) {
        setNotice(result.noResultsMessage);
      } else {
        setNotice("");
      }
    } catch (err) {
      setItems([]);
      setError(getApiErrorMessage(err, "Unable to load service packages."));
    } finally {
      setLoading(false);
    }
  }, [serviceType, search, minPrice, maxPrice, category, channel, coverage, city, sameDayOnly]);

  useEffect(() => {
    const t = setTimeout(load, 280);
    return () => clearTimeout(t);
  }, [load]);

  const selectedSet = useMemo(
    () => new Set(compare.packageKeys || []),
    [compare.packageKeys]
  );

  const addToCompare = (pkg) => {
    setNotice("");
    const current = readCompareSelection();
    if (current.packageKeys.includes(pkg.packageKey)) {
      writeCompareSelection({
        ...current,
        packageKeys: current.packageKeys.filter((k) => k !== pkg.packageKey),
      });
      setCompare(readCompareSelection());
      return;
    }

    if (
      current.packageKeys.length > 0 &&
      current.serviceType &&
      current.serviceType !== pkg.serviceType
    ) {
      setError(
        `Comparison is limited to one category. Clear your ${current.serviceType} selection before adding ${pkg.serviceType} packages.`
      );
      return;
    }

    if (current.packageKeys.length >= MAX_COMPARE) {
      setError(`You can compare at most ${MAX_COMPARE} packages. Remove one to add another.`);
      return;
    }

    writeCompareSelection({
      serviceType: pkg.serviceType,
      packageKeys: [...current.packageKeys, pkg.packageKey],
    });
    setCompare(readCompareSelection());
    setError("");
    setNotice(`Added “${pkg.packageName}” to comparison (${current.packageKeys.length + 1}/${MAX_COMPARE}).`);
  };

  const openProfile = (userId) => {
    if (onOpenProfile) onOpenProfile({ userId });
    else navigateToView?.(VIEW_KEYS.PUBLIC_PROFILE, { userId });
  };

  return (
    <>
      <PageHeader
        title="Discover Services"
        icon="🧩"
        subtitle="Browse Marketing and Courier packages — compare up to three of the same type."
      />

      <div className="mb-4 flex flex-wrap gap-2">
        {CATEGORIES.map((c) => (
          <button
            key={c.value}
            type="button"
            onClick={() => {
              setServiceType(c.value);
              setCategory("");
              setChannel("");
              setCoverage("");
              setCity("");
              setSameDayOnly(false);
            }}
            className={`rounded-full border px-4 py-1.5 text-xs font-semibold ${
              serviceType === c.value
                ? "border-slate-800 bg-slate-800 text-white"
                : "border-slate-200 bg-white text-slate-700 hover:border-slate-300"
            }`}
          >
            {c.label}
          </button>
        ))}
        <button
          type="button"
          onClick={() => navigateToView?.(VIEW_KEYS.COMPARE_SERVICES)}
          className="ml-auto rounded-xl bg-blue-600 px-4 py-1.5 text-xs font-semibold text-white hover:bg-blue-500"
        >
          Compare Services ({compare.packageKeys?.length || 0}/{MAX_COMPARE})
        </button>
      </div>

      <div className="mb-4 grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm md:grid-cols-4">
        <SmartSearchInput
          value={search}
          onChange={setSearch}
          placeholder="Search by city, provider, or package…"
          types="service,marketing,courier"
          className="md:col-span-2"
        />
        <label className="text-xs font-semibold text-slate-600">
          City
          <select
            value={city}
            onChange={(e) => setCity(e.target.value)}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm"
          >
            <option value="">All cities</option>
            {meta.cities.map((c) => (
              <option key={c} value={c}>
                {c}
              </option>
            ))}
          </select>
        </label>
        <label className="text-xs font-semibold text-slate-600">
          Min price
          <input
            type="number"
            min="0"
            value={minPrice}
            onChange={(e) => setMinPrice(e.target.value)}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm"
          />
        </label>
        <label className="text-xs font-semibold text-slate-600">
          Max price
          <input
            type="number"
            min="0"
            value={maxPrice}
            onChange={(e) => setMaxPrice(e.target.value)}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm"
          />
        </label>
        <label className="text-xs font-semibold text-slate-600">
          Category
          <select
            value={category}
            onChange={(e) => setCategory(e.target.value)}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm"
          >
            <option value="">All categories</option>
            {meta.categories.map((c) => (
              <option key={c} value={c}>
                {c}
              </option>
            ))}
          </select>
        </label>
        {(serviceType === "Marketing" || serviceType === "all") && (
          <label className="text-xs font-semibold text-slate-600">
            Channel
            <select
              value={channel}
              onChange={(e) => setChannel(e.target.value)}
              className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm"
            >
              <option value="">All channels</option>
              {meta.channels.map((c) => (
                <option key={c} value={c}>
                  {c}
                </option>
              ))}
            </select>
          </label>
        )}
        {(serviceType === "Courier" || serviceType === "all") && (
          <>
            <label className="text-xs font-semibold text-slate-600">
              Coverage
              <select
                value={coverage}
                onChange={(e) => setCoverage(e.target.value)}
                className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm"
              >
                <option value="">All coverage</option>
                {meta.coverageAreas.map((c) => (
                  <option key={c} value={c}>
                    {c}
                  </option>
                ))}
              </select>
            </label>
            <label className="flex items-center gap-2 text-sm text-slate-700 md:mt-6">
              <input
                type="checkbox"
                checked={sameDayOnly}
                onChange={(e) => setSameDayOnly(e.target.checked)}
              />
              Same-day / express only
            </label>
          </>
        )}
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}
      {notice && <p className="mb-3 text-sm text-emerald-700">{notice}</p>}

      {loading ? (
        <div className="rounded-2xl bg-white p-10 text-center text-slate-500 shadow-sm">
          Loading service packages…
        </div>
      ) : items.length === 0 ? (
        <div className="rounded-2xl bg-white p-10 text-center text-slate-500 shadow-sm">
          {notice || "No service packages available yet."}
        </div>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
          {items.map((pkg) => {
            const selected = selectedSet.has(pkg.packageKey);
            const img = resolveMediaUrl(pkg.providerImageUrl);
            return (
              <article
                key={pkg.packageKey}
                className="flex flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm"
              >
                <div className="flex items-center gap-3 border-b border-slate-100 px-4 py-3">
                  {img ? (
                    <img src={img} alt="" className="h-10 w-10 rounded-full object-cover" />
                  ) : (
                    <div className="flex h-10 w-10 items-center justify-center rounded-full bg-slate-100 text-xs font-semibold text-slate-500">
                      {(pkg.providerName || "?").slice(0, 2).toUpperCase()}
                    </div>
                  )}
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-slate-900">{pkg.providerName}</p>
                    <p className="text-[11px] uppercase tracking-wide text-slate-500">
                      {pkg.serviceType}
                      {pkg.city ? ` · ${pkg.city}` : ""}
                    </p>
                  </div>
                </div>
                <div className="flex flex-1 flex-col gap-2 px-4 py-3">
                  <h3 className="text-base font-semibold text-slate-900">{pkg.packageName}</h3>
                  <p className="line-clamp-3 text-sm text-slate-600">
                    {pkg.shortDescription || "No description provided."}
                  </p>
                  <p className="text-lg font-bold text-slate-900">
                    {pkg.price > 0 ? money(pkg.price, pkg.currency) : "Price not specified"}
                    {pkg.priceUnit ? (
                      <span className="ml-1 text-xs font-medium text-slate-500">/ {pkg.priceUnit}</span>
                    ) : null}
                  </p>
                  {pkg.highlights?.length > 0 && (
                    <ul className="mt-1 space-y-1">
                      {pkg.highlights.slice(0, 3).map((h) => (
                        <li key={h} className="text-xs text-slate-600">
                          • {h}
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
                <div className="flex gap-2 border-t border-slate-100 px-4 py-3">
                  <button
                    type="button"
                    onClick={() => openProfile(pkg.providerUserId)}
                    className="flex-1 rounded-xl border border-slate-300 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                  >
                    View Profile
                  </button>
                  <button
                    type="button"
                    onClick={() => addToCompare(pkg)}
                    className={`flex-1 rounded-xl px-3 py-2 text-xs font-semibold text-white ${
                      selected ? "bg-amber-600 hover:bg-amber-500" : "bg-slate-800 hover:bg-slate-700"
                    }`}
                  >
                    {selected ? "Remove" : "Add to Compare"}
                  </button>
                </div>
              </article>
            );
          })}
        </div>
      )}
    </>
  );
}
