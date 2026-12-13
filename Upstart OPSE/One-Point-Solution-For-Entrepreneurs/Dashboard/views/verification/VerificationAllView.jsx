import React, { useState, useEffect } from "react";
import PageHeader from "../../components/common/PageHeader";
import { fetchAllVerifications } from "../../../src/api/verificationApi";

export default function VerificationAllView() {
  const [records, setRecords] = useState([]);
  const [filter, setFilter] = useState("all");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchAllVerifications()
      .then(setRecords)
      .catch(() => setRecords([]))
      .finally(() => setLoading(false));
  }, []);

  const filtered = records.filter((r) => {
    if (filter === "verified")
    {
      return r.isVerified || r.status === "approved";
    }
    if (filter === "pending")
    {
      return !r.isVerified && r.status !== "rejected";
    }
    if (filter === "rejected")
    {
      return r.status === "rejected";
    }
    return true;
  });

  return (
    <>
      <PageHeader title="Verification Records" icon="🏬" />
      <div className="flex gap-2 mb-4">
        {["all", "verified", "pending", "rejected"].map((f) => (
          <button
            key={f}
            type="button"
            onClick={() => setFilter(f)}
            className={`px-3 py-1.5 rounded-full text-sm capitalize ${
              filter === f ? "bg-blue-600 text-white" : "bg-white border border-slate-200"
            }`}
          >
            {f}
          </button>
        ))}
      </div>
      <div className="bg-white rounded-xl shadow-md overflow-hidden">
        {loading ? (
          <div className="p-8 text-center text-slate-500">Loading...</div>
        ) : (
          <table className="w-full">
            <thead className="bg-slate-100 border-b">
              <tr>
                <th className="px-6 py-4 text-left text-sm font-semibold">User</th>
                <th className="px-6 py-4 text-left text-sm font-semibold">Role</th>
                <th className="px-6 py-4 text-left text-sm font-semibold">Status</th>
                <th className="px-6 py-4 text-left text-sm font-semibold">Reviewed</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((record) => (
                <tr key={record.userId ?? record.id} className="border-b hover:bg-slate-50">
                  <td className="px-6 py-4 text-sm">{record.userName ?? record.username ?? record.email}</td>
                  <td className="px-6 py-4 text-sm capitalize">{record.role}</td>
                  <td className="px-6 py-4 text-sm capitalize">{record.verificationStatus ?? record.status ?? (record.isVerified ? "verified" : "pending")}</td>
                  <td className="px-6 py-4 text-sm">{record.submittedAt ? new Date(record.submittedAt).toLocaleDateString() : record.reviewedAt ? new Date(record.reviewedAt).toLocaleDateString() : "—"}</td>
                </tr>
              ))}
              {filtered.length === 0 && (
                <tr>
                  <td colSpan={4} className="px-6 py-8 text-center text-slate-500">No records.</td>
                </tr>
              )}
            </tbody>
          </table>
        )}
      </div>
    </>
  );
}
