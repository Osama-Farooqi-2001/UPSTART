import React, { useState, useEffect } from "react";
import PageHeader from "../../components/common/PageHeader";
import { fetchUserReport } from "../../../src/api/adminApi";
import { getApiErrorMessage } from "../../../src/api/authApi";

export default function UserReportsView() {
  const [report, setReport] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    const to = new Date().toISOString().slice(0, 10);
    const from = new Date(Date.now() - 90 * 86400000).toISOString().slice(0, 10);
    fetchUserReport(from, to)
      .then(setReport)
      .catch((err) => setError(getApiErrorMessage(err, "Unable to load user report.")))
      .finally(() => setLoading(false));
  }, []);

  return (
    <>
      <PageHeader title="User Reports" icon="📈" subtitle="Platform user metrics (last 90 days)." />
      {loading && <p className="text-slate-500">Loading...</p>}
      {error && <p className="text-sm text-red-600">{error}</p>}
      {report && (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <StatCard label="Total users" value={report.totalUsers} />
          <StatCard label="Active users" value={report.activeUsers} />
          <StatCard label="Inactive users" value={report.inactiveUsers} />
          <StatCard label="New users" value={report.newUsers} />
        </div>
      )}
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
