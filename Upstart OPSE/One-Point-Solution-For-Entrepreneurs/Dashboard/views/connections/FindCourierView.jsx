import React, { useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import ServiceSearchPanel from "../../components/search/ServiceSearchPanel";
import { VIEW_KEYS } from "../../constants/views";
import { compareCouriers } from "../../../src/api/couriersApi";

export default function FindCourierView({ onOpenProfile }) {
  const [fromCity, setFromCity] = useState("Karachi");
  const [toCity, setToCity] = useState("Lahore");
  const [weightKg, setWeightKg] = useState("5");
  const [sameDay, setSameDay] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [results, setResults] = useState(null);

  async function handleCompare(e) {
    e.preventDefault();
    setLoading(true);
    setError("");
    setMessage("");
    try {
      const data = await compareCouriers({
        fromCity: fromCity.trim(),
        toCity: toCity.trim(),
        weightKg: Number(weightKg) || undefined,
        sameDay,
      });
      setResults(data.items);
      setMessage(data.message || "");
    } catch (err) {
      setResults([]);
      setError(err?.response?.data?.message || err?.message || "Compare failed.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <>
      <PageHeader
        title="Find Couriers"
        icon="🚚"
        subtitle="Compare courier services, rates, and delivery coverage."
      />

      <form
        onSubmit={handleCompare}
        className="mb-6 bg-white rounded-2xl border border-slate-200 p-4 shadow-sm"
      >
        <div className="grid md:grid-cols-5 gap-3 items-end">
          <div>
            <label className="block text-xs font-semibold text-slate-600 mb-1">From city</label>
            <input
              value={fromCity}
              onChange={(e) => setFromCity(e.target.value)}
              required
              className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
              placeholder="Karachi"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-600 mb-1">To city</label>
            <input
              value={toCity}
              onChange={(e) => setToCity(e.target.value)}
              required
              className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
              placeholder="Lahore"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-600 mb-1">Weight (kg)</label>
            <input
              type="number"
              min="0.1"
              step="0.1"
              value={weightKg}
              onChange={(e) => setWeightKg(e.target.value)}
              className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
            />
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-700 pb-2">
            <input
              type="checkbox"
              checked={sameDay}
              onChange={(e) => setSameDay(e.target.checked)}
              className="rounded border-slate-300"
            />
            Same-day only
          </label>
          <button
            type="submit"
            disabled={loading}
            className="rounded-xl bg-indigo-600 text-white font-semibold px-4 py-2.5 hover:bg-indigo-500 disabled:opacity-60"
          >
            {loading ? "Comparing…" : "Compare"}
          </button>
        </div>
      </form>

      {error && (
        <div className="mb-4 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
        </div>
      )}

      {results && (
        <div className="mb-8 bg-white rounded-2xl border border-slate-200 overflow-hidden shadow-sm">
          <div className="px-4 py-3 border-b border-slate-100 flex items-center justify-between">
            <h3 className="font-semibold text-slate-900">Comparison results</h3>
            <span className="text-xs text-slate-500">{results.length} courier(s)</span>
          </div>
          {message && (
            <div className="px-4 py-2 text-sm text-amber-700 bg-amber-50 border-b border-amber-100">
              {message}
            </div>
          )}
          {results.length === 0 ? (
            <div className="p-6 text-sm text-slate-500">No couriers matched these filters.</div>
          ) : (
            <div className="overflow-x-auto">
              <table className="min-w-full text-sm">
                <thead className="bg-slate-50 text-slate-600">
                  <tr>
                    <th className="text-left px-4 py-3 font-semibold">#</th>
                    <th className="text-left px-4 py-3 font-semibold">Courier</th>
                    <th className="text-left px-4 py-3 font-semibold">Rate (PKR)</th>
                    <th className="text-left px-4 py-3 font-semibold">ETA (days)</th>
                    <th className="text-left px-4 py-3 font-semibold">Same-day</th>
                    <th className="text-left px-4 py-3 font-semibold">Vehicle</th>
                    <th className="text-left px-4 py-3 font-semibold">Rating</th>
                    <th className="text-left px-4 py-3 font-semibold">Coverage</th>
                    <th className="text-left px-4 py-3 font-semibold" />
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {results.map((row, idx) => (
                    <tr key={row.providerId} className="hover:bg-slate-50">
                      <td className="px-4 py-3 text-slate-500">{idx + 1}</td>
                      <td className="px-4 py-3 font-medium text-slate-900">{row.name}</td>
                      <td className="px-4 py-3">
                        {row.rate > 0 ? row.rate.toLocaleString() : "Contact"}
                      </td>
                      <td className="px-4 py-3">{row.deliveryDays || "—"}</td>
                      <td className="px-4 py-3">{row.sameDay ? "Yes" : "No"}</td>
                      <td className="px-4 py-3">{row.vehicleType || "—"}</td>
                      <td className="px-4 py-3">
                        {row.averageRating > 0 ? row.averageRating.toFixed(1) : "New"}
                      </td>
                      <td className="px-4 py-3">
                        <span
                          className={`inline-flex rounded-full px-2 py-0.5 text-xs font-semibold border ${
                            row.coverageMatch
                              ? "bg-emerald-50 text-emerald-700 border-emerald-200"
                              : "bg-slate-50 text-slate-600 border-slate-200"
                          }`}
                        >
                          {row.coverageMatch ? "Match" : "Partial"}
                        </span>
                      </td>
                      <td className="px-4 py-3">
                        <button
                          type="button"
                          onClick={() =>
                            onOpenProfile?.(VIEW_KEYS.PUBLIC_PROFILE, {
                              userId: row.providerId,
                            })
                          }
                          className="text-indigo-600 font-semibold hover:underline"
                        >
                          View
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      <div className="mb-3 flex items-center gap-3">
        <div className="h-px flex-1 bg-slate-200" />
        <span className="text-xs font-semibold uppercase tracking-wide text-slate-400">
          Or browse couriers
        </span>
        <div className="h-px flex-1 bg-slate-200" />
      </div>

      <ServiceSearchPanel
        defaultType="courier"
        title="Couriers"
        onOpenProfile={(provider) =>
          onOpenProfile?.(VIEW_KEYS.PUBLIC_PROFILE, {
            userId: provider.id ?? provider.userId,
          })
        }
        categories={["Same-day", "Intercity", "International", "Bulk", "Express"]}
      />
    </>
  );
}
