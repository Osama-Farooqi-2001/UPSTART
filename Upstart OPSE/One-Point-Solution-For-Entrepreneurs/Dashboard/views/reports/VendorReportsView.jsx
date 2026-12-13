import React, { useState, useEffect } from "react";
import PageHeader from "../../components/common/PageHeader";
import { fetchUserReport, fetchBookingReport } from "../../../src/api/adminApi";
import { getApiErrorMessage } from "../../../src/api/authApi";

export default function VendorReportsView() {
  const [users, setUsers] = useState(null);
  const [bookings, setBookings] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    const to = new Date().toISOString().slice(0, 10);
    const from = new Date(Date.now() - 90 * 86400000).toISOString().slice(0, 10);
    Promise.all([fetchUserReport(from, to), fetchBookingReport(from, to)])
      .then(([u, b]) => {
        setUsers(u);
        setBookings(b);
      })
      .catch((err) => setError(getApiErrorMessage(err, "Unable to load reports.")))
      .finally(() => setLoading(false));
  }, []);

  return (
    <>
      <PageHeader title="Vendor & Platform Reports" icon="📈" subtitle="Summary metrics (last 90 days)." />
      {loading && <p className="text-slate-500">Loading...</p>}
      {error && <p className="text-sm text-red-600">{error}</p>}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {users && (
          <>
            <StatCard label="Verified providers (active)" value={users.activeUsers} />
            <StatCard label="New signups" value={users.newUsers} />
          </>
        )}
        {bookings && <StatCard label="Total bookings" value={bookings.count} />}
      </div>
    </>
  );
}

function StatCard({ label, value }) {
  return (
    <div className="bg-white rounded-xl shadow-md p-6">
      <p className="text-sm text-slate-500">{label}</p>
      <p className="text-3xl font-bold text-slate-900 mt-2">{value ?? "—"}</p>
    </div>
  );
}
