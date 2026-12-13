import React, { useState, useEffect } from "react";
import PageHeader from "../../components/common/PageHeader";
import { fetchBookingReport } from "../../../src/api/adminApi";
import { getApiErrorMessage } from "../../../src/api/authApi";

export default function MentorReportsView() {
  const [report, setReport] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    const to = new Date().toISOString().slice(0, 10);
    const from = new Date(Date.now() - 90 * 86400000).toISOString().slice(0, 10);
    fetchBookingReport(from, to)
      .then(setReport)
      .catch((err) => setError(getApiErrorMessage(err, "Unable to load booking report.")))
      .finally(() => setLoading(false));
  }, []);

  const items = report?.items ?? [];

  return (
    <>
      <PageHeader title="Mentor / Booking Reports" icon="📈" subtitle="Booking counts by status (last 90 days)." />
      {loading && <p className="text-slate-500">Loading...</p>}
      {error && <p className="text-sm text-red-600">{error}</p>}
      {report && (
        <>
          <p className="text-sm text-slate-600 mb-4">Total bookings in range: {report.count ?? items.length}</p>
          <div className="bg-white rounded-xl shadow-md overflow-hidden">
            <table className="w-full">
              <thead className="bg-slate-100 border-b">
                <tr>
                  <th className="px-6 py-4 text-left text-sm font-semibold">Status</th>
                  <th className="px-6 py-4 text-left text-sm font-semibold">Count</th>
                </tr>
              </thead>
              <tbody>
                {items.map((row, i) => (
                  <tr key={i} className="border-b">
                    <td className="px-6 py-4 text-sm capitalize">{row.status ?? "—"}</td>
                    <td className="px-6 py-4 text-sm font-semibold">{row.totalBookings ?? row.count ?? "—"}</td>
                  </tr>
                ))}
                {items.length === 0 && (
                  <tr>
                    <td colSpan={2} className="px-6 py-8 text-center text-slate-500">No booking data in range.</td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </>
      )}
    </>
  );
}
