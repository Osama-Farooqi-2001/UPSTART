import React, { useCallback, useEffect, useState } from "react";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  CONNECTION_STATUS,
  cancelConnectionRequest,
  fetchConnectionStatus,
  fetchInteractionSafety,
  sendConnectionRequest,
} from "../../../src/api/connectionsApi";
import { normalizeRole, ROLES, isServiceProvider } from "../../constants/roles";

const INTRO_MAX = 500;

export default function ConnectButton({
  provider,
  currentUserRole,
  className = "",
  onStatusChange,
}) {
  const targetUserId = provider?.userId ?? provider?.id;
  const role = normalizeRole(currentUserRole);
  const targetRole = normalizeRole(provider?.role ?? provider?.targetType);
  const canConnect =
    role === ROLES.ENTREPRENEUR && isServiceProvider(targetRole) && Boolean(targetUserId);

  const [status, setStatus] = useState(
    provider?.connectionStatus ?? CONNECTION_STATUS.NONE
  );
  const [connectionId, setConnectionId] = useState(provider?.connectionId ?? null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [showIntro, setShowIntro] = useState(false);
  const [intro, setIntro] = useState("");
  const [needsAck, setNeedsAck] = useState(false);
  const [acked, setAcked] = useState(false);

  const refreshStatus = useCallback(async () => {
    if (!canConnect || !targetUserId)
    {
      return;
    }
    try {
      const result = await fetchConnectionStatus(targetUserId);
      setStatus(result.connectionStatus);
      setConnectionId(result.connectionId);
      onStatusChange?.(result);
    } catch {
      /* keep local status */
    }
  }, [canConnect, targetUserId, onStatusChange]);

  useEffect(() => {
    if (provider?.connectionStatus) {
      setStatus(provider.connectionStatus);
    }
    refreshStatus();
  }, [provider?.connectionStatus, refreshStatus]);

  if (!canConnect)
  {
    return null;
  }

  const openComposer = async (e) => {
    e?.stopPropagation?.();
    setError("");
    setSuccess("");
    setBusy(true);
    try {
      const safety = await fetchInteractionSafety(targetUserId);
      setNeedsAck(safety?.allowed === false);
      setAcked(false);
      setShowIntro(true);
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to check verification status."));
    } finally {
      setBusy(false);
    }
  };

  const submitRequest = async (e) => {
    e?.stopPropagation?.();
    setError("");
    setSuccess("");

    if (intro.trim().length > INTRO_MAX) {
      setError(`Intro message cannot exceed ${INTRO_MAX} characters.`);
      return;
    }
    if (needsAck && !acked) {
      setError("Please acknowledge the unverified-user warning to continue.");
      return;
    }

    setBusy(true);
    try {
      const data = await sendConnectionRequest({
        targetUserId,
        introMessage: intro.trim(),
        unverifiedRiskAcknowledged: needsAck ? acked : false,
      });
      const nextStatus =
        data?.connection?.status === "Accepted"
          ? CONNECTION_STATUS.CONNECTED
          : CONNECTION_STATUS.PENDING_OUTGOING;
      const newId =
        data?.connection?.id ??
        data?.connection?.connectionId ??
        data?.request?.id ??
        data?.request?.connectionId ??
        null;
      setStatus(nextStatus);
      setConnectionId(newId);
      setShowIntro(false);
      setIntro("");
      setSuccess(
        nextStatus === CONNECTION_STATUS.CONNECTED
          ? "You are already connected."
          : "Connection request sent."
      );
      onStatusChange?.({
        connectionStatus: nextStatus,
        connectionId: newId,
      });
      if (!newId && nextStatus === CONNECTION_STATUS.PENDING_OUTGOING) {
        await refreshStatus();
      }
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to send connection request."));
    } finally {
      setBusy(false);
    }
  };

  const cancelPending = async (e) => {
    e?.stopPropagation?.();
    setBusy(true);
    setError("");
    try {
      let id = connectionId;
      if (!id) {
        const result = await fetchConnectionStatus(targetUserId);
        setStatus(result.connectionStatus);
        setConnectionId(result.connectionId);
        id = result.connectionId;
        if (result.connectionStatus !== CONNECTION_STATUS.PENDING_OUTGOING || !id) {
          setError("No pending connection request to cancel.");
          return;
        }
      }
      if (!window.confirm("Cancel this connection request?")) {
        return;
      }
      await cancelConnectionRequest(id);
      setStatus(CONNECTION_STATUS.NONE);
      setConnectionId(null);
      setSuccess("Connection request cancelled.");
      onStatusChange?.({ connectionStatus: CONNECTION_STATUS.NONE, connectionId: null });
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to cancel request."));
    } finally {
      setBusy(false);
    }
  };

  let label = "Connect";
  let action = openComposer;
  let buttonClass =
    "bg-blue-600 text-white hover:bg-blue-500 border-transparent";

  if (status === CONNECTION_STATUS.PENDING_OUTGOING) {
    label = "Pending";
    action = cancelPending;
    buttonClass = "bg-amber-50 text-amber-800 border-amber-200 hover:bg-amber-100";
  } else if (status === CONNECTION_STATUS.PENDING_INCOMING) {
    label = "Respond in Pending";
    action = null;
    buttonClass = "bg-slate-100 text-slate-600 border-slate-200 cursor-default";
  } else if (status === CONNECTION_STATUS.CONNECTED) {
    label = "Connected";
    action = null;
    buttonClass = "bg-emerald-50 text-emerald-700 border-emerald-200 cursor-default";
  }

  return (
    <div className={`relative ${className}`} onClick={(e) => e.stopPropagation()}>
      <button
        type="button"
        disabled={busy || !action}
        onClick={action || undefined}
        className={`w-full px-4 py-2 rounded-xl text-sm font-semibold border transition disabled:opacity-60 ${buttonClass}`}
        title={
          status === CONNECTION_STATUS.PENDING_OUTGOING
            ? "Click to cancel pending request"
            : undefined
        }
      >
        {busy ? "Please wait…" : label}
      </button>

      {error && <p className="mt-2 text-xs text-red-600 max-w-[220px]">{error}</p>}
      {success && !showIntro && (
        <p className="mt-2 text-xs text-emerald-600 max-w-[220px]">{success}</p>
      )}

      {showIntro && (
        <div className="absolute right-0 z-20 mt-2 w-80 rounded-2xl border border-slate-200 bg-white p-4 shadow-xl">
          <h4 className="font-semibold text-slate-900">Send connection request</h4>
          <p className="mt-1 text-xs text-slate-500">
            Optional short intro (max {INTRO_MAX} characters).
          </p>
          <textarea
            value={intro}
            onChange={(e) => setIntro(e.target.value)}
            rows={3}
            maxLength={INTRO_MAX}
            placeholder="Hi — I'd like to connect about…"
            className="mt-3 w-full rounded-xl border border-slate-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-200"
          />
          <p className="mt-1 text-right text-[11px] text-slate-400">
            {intro.trim().length}/{INTRO_MAX}
          </p>

          {needsAck && (
            <label className="mt-2 flex items-start gap-2 text-xs text-amber-800 bg-amber-50 border border-amber-100 rounded-xl p-2">
              <input
                type="checkbox"
                className="mt-0.5"
                checked={acked}
                onChange={(e) => setAcked(e.target.checked)}
              />
              <span>
                This user is not verified. I understand the risk and still want to send a
                connection request.
              </span>
            </label>
          )}

          {error && <p className="mt-2 text-xs text-red-600">{error}</p>}

          <div className="mt-3 flex justify-end gap-2">
            <button
              type="button"
              className="px-3 py-1.5 text-sm rounded-lg text-slate-600 hover:bg-slate-50"
              onClick={() => setShowIntro(false)}
              disabled={busy}
            >
              Cancel
            </button>
            <button
              type="button"
              className="px-3 py-1.5 text-sm rounded-lg bg-blue-600 text-white font-semibold hover:bg-blue-500 disabled:opacity-60"
              onClick={submitRequest}
              disabled={busy}
            >
              {busy ? "Sending…" : "Send"}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
