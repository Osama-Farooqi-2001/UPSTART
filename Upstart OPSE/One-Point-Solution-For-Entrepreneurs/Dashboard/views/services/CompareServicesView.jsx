import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import { VIEW_KEYS } from "../../constants/views";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  compareServicePackages,
  discoverServicePackages,
  readCompareSelection,
  writeCompareSelection,
} from "../../../src/api/serviceDiscoveryApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";

const MAX_COMPARE = 3;

function statusClass(status) {
  switch (status) {
    case "Included":
      return "text-emerald-700 font-semibold";
    case "NotIncluded":
    case "NotAvailable":
      return "text-slate-400";
    case "NotSpecified":
      return "text-slate-400 italic";
    default:
      return "text-slate-800";
  }
}

export default function CompareServicesView({ navigateToView, onOpenProfile, viewParams = {} }) {
  const [serviceType, setServiceType] = useState(
    () => readCompareSelection().serviceType || "Marketing"
  );
  const [selection, setSelection] = useState(() => readCompareSelection());
  const [pickerItems, setPickerItems] = useState([]);
  const [result, setResult] = useState(null);
  const [loading, setLoading] = useState(false);
  const [pickerLoading, setPickerLoading] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");

  useEffect(() => {
    const sync = () => setSelection(readCompareSelection());
    window.addEventListener("upstart:compare-changed", sync);
    return () => window.removeEventListener("upstart:compare-changed", sync);
  }, []);

  useEffect(() => {
    if (viewParams.serviceType === "Marketing" || viewParams.serviceType === "Courier") {
      setServiceType(viewParams.serviceType);
    }
  }, [viewParams.serviceType]);

  const loadPicker = useCallback(async () => {
    setPickerLoading(true);
    try {
      const data = await discoverServicePackages({
        serviceType,
        take: 100,
      });
      setPickerItems(data.items);
    } catch (err) {
      setPickerItems([]);
      setError(getApiErrorMessage(err, "Unable to load packages for comparison."));
    } finally {
      setPickerLoading(false);
    }
  }, [serviceType]);

  useEffect(() => {
    loadPicker();
  }, [loadPicker]);

  const runCompare = useCallback(async () => {
    const keys = selection.packageKeys || [];
    if (keys.length === 0) {
      setResult(null);
      return;
    }
    setLoading(true);
    setError("");
    try {
      const data = await compareServicePackages({
        serviceType: selection.serviceType || serviceType,
        packageKeys: keys,
      });
      setResult(data);
      setNotice(data.summary || "");
    } catch (err) {
      setResult(null);
      setError(getApiErrorMessage(err, "Comparison failed."));
    } finally {
      setLoading(false);
    }
  }, [selection, serviceType]);

  useEffect(() => {
    runCompare();
  }, [runCompare]);

  const switchType = (type) => {
    setServiceType(type);
    writeCompareSelection({ serviceType: type, packageKeys: [] });
    setSelection(readCompareSelection());
    setResult(null);
    setError("");
    setNotice("");
  };

  const toggleKey = (pkg) => {
    setError("");
    const current = readCompareSelection();
    if (current.packageKeys.includes(pkg.packageKey)) {
      writeCompareSelection({
        serviceType,
        packageKeys: current.packageKeys.filter((k) => k !== pkg.packageKey),
      });
      setSelection(readCompareSelection());
      return;
    }
    if (current.packageKeys.length >= MAX_COMPARE) {
      setError(`You can compare at most ${MAX_COMPARE} packages.`);
      return;
    }
    if (pkg.serviceType !== serviceType) {
      setError("Marketing and Courier packages cannot be mixed in one comparison.");
      return;
    }
    writeCompareSelection({
      serviceType,
      packageKeys: [...current.packageKeys, pkg.packageKey],
    });
    setSelection(readCompareSelection());
  };

  const clearAll = () => {
    writeCompareSelection({ serviceType, packageKeys: [] });
    setSelection(readCompareSelection());
    setResult(null);
    setNotice("");
  };

  const openProfile = (userId) => {
    if (onOpenProfile) onOpenProfile({ userId });
    else navigateToView?.(VIEW_KEYS.PUBLIC_PROFILE, { userId });
  };

  const selectedKeys = selection.packageKeys || [];
  const attributeRows = result?.attributeLabels || [];

  return (
    <>
      <PageHeader
        title="Compare Services"
        icon="⚖️"
        subtitle="Compare up to three Marketing packages or three Courier packages side by side."
      />

      <div className="mb-4 flex flex-wrap items-center gap-2">
        {["Marketing", "Courier"].map((type) => (
          <button
            key={type}
            type="button"
            onClick={() => switchType(type)}
            className={`rounded-full border px-4 py-1.5 text-xs font-semibold ${
              serviceType === type
                ? "border-slate-800 bg-slate-800 text-white"
                : "border-slate-200 bg-white text-slate-700"
            }`}
          >
            {type} Comparison
          </button>
        ))}
        <button
          type="button"
          onClick={() => navigateToView?.(VIEW_KEYS.DISCOVER_SERVICES)}
          className="rounded-xl border border-slate-300 px-3 py-1.5 text-xs font-semibold text-slate-700"
        >
          ← Discover Services
        </button>
        <button
          type="button"
          onClick={clearAll}
          disabled={selectedKeys.length === 0}
          className="ml-auto rounded-xl border border-red-200 px-3 py-1.5 text-xs font-semibold text-red-700 disabled:opacity-40"
        >
          Clear selection
        </button>
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}
      {notice && <p className="mb-3 text-sm text-slate-600">{notice}</p>}

      <section className="mb-6 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
        <div className="mb-3 flex items-center justify-between gap-3">
          <h2 className="text-sm font-semibold text-slate-900">
            Select packages ({selectedKeys.length}/{MAX_COMPARE})
          </h2>
          <p className="text-xs text-slate-500">Same category only — Marketing or Courier.</p>
        </div>
        {pickerLoading ? (
          <p className="text-sm text-slate-500">Loading packages…</p>
        ) : pickerItems.length === 0 ? (
          <p className="text-sm text-slate-500">No {serviceType.toLowerCase()} packages available.</p>
        ) : (
          <div className="grid max-h-64 gap-2 overflow-y-auto sm:grid-cols-2 lg:grid-cols-3">
            {pickerItems.map((pkg) => {
              const checked = selectedKeys.includes(pkg.packageKey);
              return (
                <label
                  key={pkg.packageKey}
                  className={`flex cursor-pointer gap-2 rounded-xl border px-3 py-2 text-sm ${
                    checked ? "border-blue-500 bg-blue-50" : "border-slate-200 hover:bg-slate-50"
                  }`}
                >
                  <input
                    type="checkbox"
                    checked={checked}
                    onChange={() => toggleKey(pkg)}
                    className="mt-1"
                  />
                  <span className="min-w-0">
                    <span className="block truncate font-medium text-slate-900">{pkg.packageName}</span>
                    <span className="block truncate text-xs text-slate-500">
                      {pkg.providerName} ·{" "}
                      {pkg.price > 0 ? `${pkg.currency} ${pkg.price}` : "Price N/S"}
                    </span>
                  </span>
                </label>
              );
            })}
          </div>
        )}
      </section>

      {loading ? (
        <div className="rounded-2xl bg-white p-10 text-center text-slate-500 shadow-sm">
          Building comparison…
        </div>
      ) : !result || result.packages.length === 0 ? (
        <div className="rounded-2xl bg-white p-10 text-center text-slate-500 shadow-sm">
          Select 1–3 {serviceType.toLowerCase()} packages above to compare real database attributes.
        </div>
      ) : (
        <>
          <div className="mb-4 grid gap-3 md:grid-cols-3">
            {result.packages.map((col) => {
              const pkg = col.package;
              const img = resolveMediaUrl(pkg.providerImageUrl);
              const isLowest = result.lowestPricePackageKey === pkg.packageKey;
              return (
                <div
                  key={pkg.packageKey}
                  className={`rounded-2xl border bg-white p-4 shadow-sm ${
                    isLowest ? "border-emerald-400 ring-1 ring-emerald-200" : "border-slate-200"
                  }`}
                >
                  <div className="mb-2 flex items-center gap-2">
                    {img ? (
                      <img src={img} alt="" className="h-9 w-9 rounded-full object-cover" />
                    ) : (
                      <div className="flex h-9 w-9 items-center justify-center rounded-full bg-slate-100 text-[10px] font-semibold">
                        {(pkg.providerName || "?").slice(0, 2).toUpperCase()}
                      </div>
                    )}
                    <div className="min-w-0">
                      <p className="truncate text-sm font-semibold">{pkg.providerName}</p>
                      {isLowest && (
                        <p className="text-[10px] font-bold uppercase tracking-wide text-emerald-700">
                          Lowest listed price
                        </p>
                      )}
                    </div>
                  </div>
                  <p className="text-sm font-medium text-slate-900">{pkg.packageName}</p>
                  <div className="mt-3 flex gap-2">
                    <button
                      type="button"
                      onClick={() => openProfile(pkg.providerUserId)}
                      className="rounded-lg bg-slate-800 px-3 py-1.5 text-[11px] font-semibold text-white"
                    >
                      View Profile
                    </button>
                    <button
                      type="button"
                      onClick={() => toggleKey(pkg)}
                      className="rounded-lg border border-slate-300 px-3 py-1.5 text-[11px] font-semibold text-slate-700"
                    >
                      Remove
                    </button>
                  </div>
                </div>
              );
            })}
          </div>

          <div className="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
            <table className="min-w-[720px] w-full text-sm">
              <thead className="bg-slate-100">
                <tr>
                  <th className="px-4 py-3 text-left font-semibold text-slate-900">Attribute</th>
                  {result.packages.map((col) => (
                    <th
                      key={col.package.packageKey}
                      className="px-4 py-3 text-left font-semibold text-slate-900"
                    >
                      {col.package.packageName}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {attributeRows.map((label) => (
                  <tr key={label} className="border-t border-slate-100 align-top">
                    <td className="px-4 py-3 font-medium text-slate-700">{label}</td>
                    {result.packages.map((col) => {
                      const attr =
                        col.attributes.find((a) => a.label === label || a.key === label) || {
                          displayValue: "Not Specified",
                          status: "NotSpecified",
                        };
                      return (
                        <td
                          key={`${col.package.packageKey}-${label}`}
                          className={`px-4 py-3 ${statusClass(attr.status)} ${
                            attr.isLowestPrice ? "bg-emerald-50 font-bold text-emerald-800" : ""
                          }`}
                        >
                          {attr.displayValue}
                        </td>
                      );
                    })}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </>
  );
}
