import React, { useCallback, useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import UserAvatar from "../../../src/components/ui/UserAvatar";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  acceptConnectionRequest,
  declineConnectionRequest,
  fetchIncomingConnectionRequests,
  fetchOutgoingConnectionRequests,
  cancelConnectionRequest,
} from "../../../src/api/connectionsApi";
import { normalizeRole, ROLES } from "../../constants/roles";
import { VIEW_KEYS } from "../../constants/views";

function formatDate(value) {
  if (!value)
  {
    return "";
  }
  try {
    return new Date(value).toLocaleString();
  } catch {
    return String(value);
  }
}

export default function PendingConnectionsView({ currentUserRole, onOpenProfile }) {
  const role = normalizeRole(currentUserRole);
  const isEntrepreneur = role === ROLES.ENTREPRENEUR;

  const [incoming, setIncoming] = useState([]);
  const [outgoing, setOutgoing] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [busyId, setBusyId] = useState(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      if (isEntrepreneur) {
        const out = await fetchOutgoingConnectionRequests();
        setOutgoing(out);
        setIncoming([]);
      } else {
        const [inc, out] = await Promise.all([
          fetchIncomingConnectionRequests(),
          fetchOutgoingConnectionRequests().catch(() => []),
        ]);
        setIncoming(inc);
        setOutgoing(out);
      }
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load connection requests."));
    } finally {
      setLoading(false);
    }
  }, [isEntrepreneur]);

  useEffect(() => {
    load();
  }, [load]);

  const accept = async (item) => {
    setBusyId(item.connectionId);
    setError("");
    setSuccess("");
    try {
      await acceptConnectionRequest(item.connectionId);
      setSuccess(`Accepted connection with ${item.fullName}.`);
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to accept request."));
    } finally {
      setBusyId(null);
    }
  };

  const decline = async (item) => {
    if (!window.confirm(`Decline connection request from ${item.fullName}?`)) return;
    setBusyId(item.connectionId);
    setError("");
    setSuccess("");
    try {
      await declineConnectionRequest(item.connectionId);
      setSuccess("Request declined. The sender can connect again later.");
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to decline request."));
    } finally {
      setBusyId(null);
    }
  };

  const cancel = async (item) => {
    const connectionId = item.connectionId ?? item.id;
    if (!connectionId) {
      setError("This request has no id. Refresh the page and try again.");
      return;
    }
    if (!window.confirm(`Cancel your request to ${item.fullName}?`)) return;
    setBusyId(connectionId);
    setError("");
    setSuccess("");
    try {
      await cancelConnectionRequest(connectionId);
      setSuccess("Connection request cancelled.");
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to cancel request."));
    } finally {
      setBusyId(null);
    }
  };

  const openProfile = (item) => {
    onOpenProfile?.(VIEW_KEYS.PUBLIC_PROFILE, { userId: item.userId });
  };

  return (
    <>
      <PageHeader
        title="Pending Connections"
        icon="🤝"
        subtitle={
          isEntrepreneur
            ? "Requests you have sent that are waiting for a response."
            : "People who want to connect with you — accept or decline like LinkedIn."
        }
      />

      {error && (
        <div className="mb-4 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
        </div>
      )}
      {success && (
        <div className="mb-4 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-700">
          {success}
        </div>
      )}

      {loading ? (
        <p className="text-center py-12 text-slate-500">Loading requests…</p>
      ) : (
        <div className="space-y-8">
          {!isEntrepreneur && (
            <section>
              <h3 className="text-sm font-semibold uppercase tracking-wide text-slate-500 mb-3">
                Incoming ({incoming.length})
              </h3>
              {incoming.length === 0 ? (
                <p className="rounded-2xl border border-dashed border-slate-200 bg-white p-8 text-center text-slate-500">
                  No pending connection requests.
                </p>
              ) : (
                <ul className="space-y-3">
                  {incoming.map((item) => (
                    <li
                      key={item.connectionId}
                      className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm"
                    >
                      <button
                        type="button"
                        className="flex items-center gap-3 text-left min-w-0"
                        onClick={() => openProfile(item)}
                      >
                        <UserAvatar
                          user={{ profileImageUrl: item.profilePicture, displayName: item.fullName }}
                          name={item.fullName}
                          role={item.role}
                          size="md"
                        />
                        <div className="min-w-0">
                          <p className="font-semibold text-slate-900 truncate">{item.fullName}</p>
                          <p className="text-xs uppercase tracking-wide text-slate-500">{item.role}</p>
                          {item.introMessage && (
                            <p className="mt-1 text-sm text-slate-600 line-clamp-2">{item.introMessage}</p>
                          )}
                          <p className="mt-1 text-xs text-slate-400">{formatDate(item.createdAt)}</p>
                        </div>
                      </button>
                      <div className="flex gap-2">
                        <button
                          type="button"
                          disabled={busyId === item.connectionId}
                          onClick={() => accept(item)}
                          className="px-4 py-2 rounded-xl bg-blue-600 text-white text-sm font-semibold hover:bg-blue-500 disabled:opacity-60"
                        >
                          Accept
                        </button>
                        <button
                          type="button"
                          disabled={busyId === item.connectionId}
                          onClick={() => decline(item)}
                          className="px-4 py-2 rounded-xl border border-slate-200 text-slate-700 text-sm font-semibold hover:bg-slate-50 disabled:opacity-60"
                        >
                          Decline
                        </button>
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          )}

          <section>
            <h3 className="text-sm font-semibold uppercase tracking-wide text-slate-500 mb-3">
              {isEntrepreneur ? `Sent (${outgoing.length})` : `Outgoing (${outgoing.length})`}
            </h3>
            {outgoing.length === 0 ? (
              <p className="rounded-2xl border border-dashed border-slate-200 bg-white p-8 text-center text-slate-500">
                {isEntrepreneur
                  ? "You have no pending outgoing requests."
                  : "No outgoing requests."}
              </p>
            ) : (
              <ul className="space-y-3">
                {outgoing.map((item) => (
                  <li
                    key={item.connectionId}
                    className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm"
                  >
                    <button
                      type="button"
                      className="flex items-center gap-3 text-left min-w-0"
                      onClick={() => openProfile(item)}
                    >
                      <UserAvatar
                        user={{ profileImageUrl: item.profilePicture, displayName: item.fullName }}
                        name={item.fullName}
                        role={item.role}
                        size="md"
                      />
                      <div className="min-w-0">
                        <p className="font-semibold text-slate-900 truncate">{item.fullName}</p>
                        <p className="text-xs uppercase tracking-wide text-slate-500">{item.role}</p>
                        <p className="mt-1 text-xs text-amber-700 font-medium">Pending</p>
                      </div>
                    </button>
                    {isEntrepreneur && (
                      <button
                        type="button"
                        disabled={busyId === item.connectionId}
                        onClick={() => cancel(item)}
                        className="px-4 py-2 rounded-xl border border-slate-200 text-slate-700 text-sm font-semibold hover:bg-slate-50 disabled:opacity-60"
                      >
                        Cancel
                      </button>
                    )}
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      )}
    </>
  );
}
