import React, { useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import ConfirmDialog from "../../components/products/ConfirmDialog";
import { archiveService, fetchAdminServices } from "../../../src/api/servicesApi";

export default function AdminServiceOfferingsView() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [pendingId, setPendingId] = useState(null);
  const [busy, setBusy] = useState(false);

  async function load() {
    setLoading(true);
    setError("");
    try {
      setItems(await fetchAdminServices());
    } catch (err) {
      setError(err?.response?.data?.message || err?.message || "Failed to load offerings.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function confirmArchive() {
    if (!pendingId) return;
    setBusy(true);
    try {
      await archiveService(pendingId);
      setPendingId(null);
      await load();
    } catch (err) {
      setError(err?.response?.data?.message || err?.message || "Archive failed.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div>
      <PageHeader
        title="Service offerings"
        icon="📦"
        subtitle="Review and archive platform marketing/mentor/courier packages."
      />
      {error && (
        <div className="mb-4 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
        </div>
      )}
      <div className="bg-white rounded-2xl border border-slate-200 overflow-hidden">
        {loading ? (
          <div className="p-6 text-slate-500 text-sm">Loading…</div>
        ) : items.length === 0 ? (
          <div className="p-6 text-slate-500 text-sm">No offerings found.</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full text-sm">
              <thead className="bg-slate-50 text-slate-600">
                <tr>
                  <th className="text-left px-4 py-3">Title</th>
                  <th className="text-left px-4 py-3">Owner</th>
                  <th className="text-left px-4 py-3">Role</th>
                  <th className="text-left px-4 py-3">Price</th>
                  <th className="text-left px-4 py-3">Status</th>
                  <th className="text-left px-4 py-3" />
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {items.map((item) => (
                  <tr key={item.id}>
                    <td className="px-4 py-3 font-medium text-slate-900">{item.title}</td>
                    <td className="px-4 py-3">{item.ownerName}</td>
                    <td className="px-4 py-3 capitalize">{item.role}</td>
                    <td className="px-4 py-3">PKR {Number(item.price).toLocaleString()}</td>
                    <td className="px-4 py-3">
                      {item.isActive && !item.savedAsDraft ? "Active" : item.isActive ? "Draft" : "Archived"}
                    </td>
                    <td className="px-4 py-3">
                      {item.isActive && (
                        <button
                          type="button"
                          onClick={() => setPendingId(item.id)}
                          className="text-rose-600 font-semibold hover:underline"
                        >
                          Archive
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
      <ConfirmDialog
        open={pendingId != null}
        title="Archive offering?"
        message="This hides the package from search and public profiles. It does not hard-delete the row."
        confirmLabel="Archive"
        danger
        busy={busy}
        onCancel={() => setPendingId(null)}
        onConfirm={confirmArchive}
      />
    </div>
  );
}
