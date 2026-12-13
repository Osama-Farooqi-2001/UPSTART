import React, { useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import {
  fetchInquiryDetail,
  fetchInquiryInbox,
  fetchMyInquiries,
  replyToInquiry,
} from "../../../src/api/inquiriesApi";

function StatusPill({ status }) {
  const tone =
    status === "Replied"
      ? "bg-emerald-50 text-emerald-700 border-emerald-200"
      : status === "Closed"
        ? "bg-slate-100 text-slate-600 border-slate-200"
        : "bg-amber-50 text-amber-700 border-amber-200";
  return (
    <span className={`inline-flex rounded-full border px-2 py-0.5 text-xs font-semibold ${tone}`}>
      {status || "Open"}
    </span>
  );
}

export default function InquiriesSplitView({ mode = "mine" }) {
  const isInbox = mode === "inbox";
  const [items, setItems] = useState([]);
  const [selectedId, setSelectedId] = useState(null);
  const [detail, setDetail] = useState(null);
  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [reply, setReply] = useState("");
  const [error, setError] = useState("");
  const [sending, setSending] = useState(false);

  async function loadList() {
    setLoading(true);
    setError("");
    try {
      const rows = isInbox ? await fetchInquiryInbox() : await fetchMyInquiries();
      setItems(rows);
      if (rows.length && !selectedId) {
        setSelectedId(rows[0].inquiryId);
      }
    } catch (err) {
      setError(err?.response?.data?.message || err?.message || "Failed to load inquiries.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadList();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [mode]);

  useEffect(() => {
    if (!selectedId) {
      setDetail(null);
      return;
    }
    setDetailLoading(true);
    fetchInquiryDetail(selectedId)
      .then(setDetail)
      .catch(() => setDetail(null))
      .finally(() => setDetailLoading(false));
  }, [selectedId]);

  async function handleReply(e) {
    e.preventDefault();
    if (!selectedId || !reply.trim()) {
      return;
    }
    setSending(true);
    setError("");
    try {
      const updated = await replyToInquiry(selectedId, reply.trim());
      setDetail(updated);
      setReply("");
      await loadList();
    } catch (err) {
      setError(err?.response?.data?.message || err?.message || "Reply failed.");
    } finally {
      setSending(false);
    }
  }

  return (
    <div>
      <PageHeader
        title={isInbox ? "Inquiry Inbox" : "My Inquiries"}
        icon="✉️"
        subtitle={
          isInbox
            ? "Quotes and contact messages sent to you"
            : "Requests you sent to providers or support"
        }
      />
      {error && (
        <div className="mb-4 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
        </div>
      )}
      <div className="grid lg:grid-cols-[320px_1fr] gap-4 min-h-[480px]">
        <div className="bg-white rounded-2xl border border-slate-200 overflow-hidden">
          {loading ? (
            <div className="p-6 text-slate-500 text-sm">Loading…</div>
          ) : items.length === 0 ? (
            <div className="p-6 text-slate-500 text-sm">No inquiries yet.</div>
          ) : (
            <ul className="divide-y divide-slate-100 max-h-[70vh] overflow-y-auto">
              {items.map((item) => (
                <li key={item.inquiryId}>
                  <button
                    type="button"
                    onClick={() => setSelectedId(item.inquiryId)}
                    className={`w-full text-left px-4 py-3 hover:bg-slate-50 ${
                      selectedId === item.inquiryId ? "bg-indigo-50" : ""
                    }`}
                  >
                    <div className="flex items-center justify-between gap-2 mb-1">
                      <span className="font-semibold text-slate-900 text-sm truncate">
                        {item.subject}
                      </span>
                      <StatusPill status={item.status} />
                    </div>
                    <p className="text-xs text-slate-500 truncate">
                      {isInbox ? item.fromName : item.toName || "Support"} · {item.category}
                    </p>
                    <p className="text-xs text-slate-400 mt-1">
                      {item.createdAt ? new Date(item.createdAt).toLocaleString() : ""}
                    </p>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-5">
          {!selectedId ? (
            <div className="text-slate-500 text-sm">Select an inquiry.</div>
          ) : detailLoading ? (
            <div className="text-slate-500 text-sm">Loading thread…</div>
          ) : !detail ? (
            <div className="text-slate-500 text-sm">Inquiry not found.</div>
          ) : (
            <div className="space-y-4">
              <div className="flex flex-wrap items-start justify-between gap-2">
                <div>
                  <h3 className="text-xl font-bold text-slate-900">{detail.subject}</h3>
                  <p className="text-sm text-slate-500 mt-1">
                    {detail.fromName}
                    {detail.fromEmail ? ` · ${detail.fromEmail}` : ""} → {detail.toName || "Support"}
                  </p>
                </div>
                <StatusPill status={detail.status} />
              </div>
              <div className="rounded-xl bg-slate-50 border border-slate-100 p-4 whitespace-pre-wrap text-slate-700 text-sm">
                {detail.message}
              </div>
              <div className="space-y-3">
                {(detail.replies || []).map((r) => (
                  <div key={r.replyId} className="rounded-xl border border-indigo-100 bg-indigo-50/40 p-4">
                    <div className="flex justify-between text-xs text-slate-500 mb-2">
                      <span className="font-semibold text-indigo-800">{r.fromName}</span>
                      <span>{r.createdAt ? new Date(r.createdAt).toLocaleString() : ""}</span>
                    </div>
                    <p className="text-sm text-slate-700 whitespace-pre-wrap">{r.message}</p>
                  </div>
                ))}
              </div>
              {isInbox && (
                <form onSubmit={handleReply} className="pt-2 border-t border-slate-100 space-y-3">
                  <textarea
                    value={reply}
                    onChange={(e) => setReply(e.target.value)}
                    rows={3}
                    required
                    minLength={5}
                    placeholder="Write a reply…"
                    className="w-full rounded-xl border border-slate-300 px-3 py-2 text-sm resize-none"
                  />
                  <button
                    type="submit"
                    disabled={sending}
                    className="px-4 py-2 rounded-xl bg-indigo-600 text-white font-semibold hover:bg-indigo-500 disabled:opacity-60"
                  >
                    {sending ? "Sending…" : "Send reply"}
                  </button>
                </form>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
