import React, { useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import UserAvatar from "../../../src/components/ui/UserAvatar";
import { getApiErrorMessage } from "../../../src/api/authApi";
import { fetchMyConnections } from "../../../src/api/connectionsApi";
import { VIEW_KEYS } from "../../constants/views";

export default function MyConnectionsView({ onOpenProfile }) {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    setLoading(true);
    fetchMyConnections()
      .then(setItems)
      .catch((err) => setError(getApiErrorMessage(err, "Unable to load connections.")))
      .finally(() => setLoading(false));
  }, []);

  return (
    <>
      <PageHeader
        title="My Connections"
        icon="🔗"
        subtitle="People you are connected with. Open a public profile to learn more."
      />

      {error && (
        <div className="mb-4 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
        </div>
      )}

      {loading ? (
        <p className="text-center py-12 text-slate-500">Loading connections…</p>
      ) : items.length === 0 ? (
        <p className="rounded-2xl border border-dashed border-slate-200 bg-white p-10 text-center text-slate-500">
          No connections yet. Discover providers and send a connection request.
        </p>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {items.map((item) => (
            <button
              key={item.connectionId}
              type="button"
              onClick={() =>
                onOpenProfile?.(VIEW_KEYS.PUBLIC_PROFILE, { userId: item.userId })
              }
              className="rounded-2xl border border-slate-200 bg-white p-5 text-left shadow-sm hover:border-blue-200 hover:shadow-md transition"
            >
              <div className="flex items-center gap-3">
                <UserAvatar
                  user={{ profileImageUrl: item.profilePicture, displayName: item.fullName }}
                  name={item.fullName}
                  role={item.role}
                  size="md"
                />
                <div className="min-w-0">
                  <p className="font-semibold text-slate-900 truncate">{item.fullName}</p>
                  <p className="text-xs uppercase tracking-wide text-slate-500">{item.role}</p>
                  <p className="mt-1 text-xs text-emerald-700 font-medium">Connected</p>
                </div>
              </div>
            </button>
          ))}
        </div>
      )}
    </>
  );
}
