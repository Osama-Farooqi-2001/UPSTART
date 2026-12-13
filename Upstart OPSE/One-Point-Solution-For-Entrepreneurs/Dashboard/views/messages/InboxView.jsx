import React, { useCallback, useEffect, useMemo, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import {
  fetchConversations,
  fetchConversation,
  sendMessage,
  markConversationRead,
  startConversation,
} from "../../../src/api/messagesApi";
import { getApiErrorMessage } from "../../../src/api/authApi";

function formatTime(value) {
  if (!value) {
    return "";
  }
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) {
    return "";
  }
  return d.toLocaleString();
}

function sortConversations(list) {
  const pinned = list.filter((c) => c.isPinned || c.isSupportThread);
  const rest = list.filter((c) => !c.isPinned && !c.isSupportThread);
  const byDate = (a, b) =>
    new Date(b.lastMessageAt ?? 0) - new Date(a.lastMessageAt ?? 0);
  return [...pinned.sort(byDate), ...rest.sort(byDate)];
}

function threadTitle(c) {
  if (!c) return "Thread";
  if (c.isSupportThread && !c.viewedAsSupport) return "Upstart Support";
  return c.otherDisplayName || c.title || "Thread";
}

export default function InboxView({ viewParams }) {
  const [conversations, setConversations] = useState([]);
  const [activeId, setActiveId] = useState(null);
  const [messages, setMessages] = useState([]);
  const [activeMeta, setActiveMeta] = useState(null);
  const [draft, setDraft] = useState("");
  const [loadingList, setLoadingList] = useState(true);
  const [loadingThread, setLoadingThread] = useState(false);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState("");
  const [canSendMessage, setCanSendMessage] = useState(true);
  const [coldMessagingRestricted, setColdMessagingRestricted] = useState(false);
  const [coldLimitMessage, setColdLimitMessage] = useState("");

  const loadList = useCallback(async () => {
    setLoadingList(true);
    try {
      const items = await fetchConversations();
      setConversations(sortConversations(items));
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load conversations."));
    } finally {
      setLoadingList(false);
    }
  }, []);

  const openConversation = useCallback(async (id) => {
    if (!id) {
      return;
    }
    setActiveId(id);
    setLoadingThread(true);
    setError("");
    try {
      const data = await fetchConversation(id);
      setActiveMeta(data.conversation);
      setMessages(data.messages ?? []);
      setCanSendMessage(data.canSendMessage !== false);
      setColdMessagingRestricted(Boolean(data.coldMessagingRestricted));
      setColdLimitMessage(data.coldLimitMessage ?? "");
      await markConversationRead(id).catch(() => {});
      setConversations((prev) =>
        prev.map((c) => (c.id === id ? { ...c, unreadCount: 0, hasUnreadOverOneHour: false } : c))
      );
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load messages."));
    } finally {
      setLoadingThread(false);
    }
  }, []);

  useEffect(() => {
    loadList();
  }, [loadList]);

  useEffect(() => {
    const convId = viewParams?.conversationId;
    const otherUserId = viewParams?.otherUserId;
    if (convId) {
      openConversation(Number(convId) || convId);
      return;
    }
    if (otherUserId && !activeId) {
      (async () => {
        try {
          const data = await startConversation({ otherUserId });
          await loadList();
          if (data.conversation?.id) {
            openConversation(data.conversation.id);
          }
        } catch (err) {
          setError(getApiErrorMessage(err, "Unable to open conversation."));
        }
      })();
    }
  }, [viewParams?.conversationId, viewParams?.otherUserId, openConversation, loadList, activeId]);

  const sorted = useMemo(() => sortConversations(conversations), [conversations]);

  const displayMessages = useMemo(() => {
    const pinned = messages.filter((m) => m.isPinned);
    const rest = messages.filter((m) => !m.isPinned);
    return [...pinned, ...rest];
  }, [messages]);

  const handleSend = async (e) => {
    e.preventDefault();
    const text = draft.trim();
    if (!text || !activeId || !canSendMessage) {
      return;
    }
    setSending(true);
    setError("");
    try {
      const msg = await sendMessage(activeId, text);
      setMessages((prev) => [...prev, { ...msg, isMine: true }]);
      setDraft("");
      if (coldMessagingRestricted) {
        setCanSendMessage(false);
      }
      loadList();
    } catch (err) {
      const message = getApiErrorMessage(err, "Unable to send message.");
      setError(message);
      if (/one message|connection request|accepted/i.test(message)) {
        setCanSendMessage(false);
        setColdMessagingRestricted(true);
      }
    } finally {
      setSending(false);
    }
  };

  return (
    <>
      <PageHeader
        title="Messages"
        icon="💬"
        subtitle="Upstart Support stays pinned at the top. Real conversations appear when someone messages you."
      />
      <div className="flex h-[calc(100vh-12rem)] min-h-[420px] flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-md md:flex-row">
        <aside className="flex max-h-56 w-full flex-col border-b border-slate-200 bg-slate-50 md:max-h-none md:max-w-sm md:border-b-0 md:border-r">
          <div className="border-b border-slate-200 px-4 py-3 text-sm font-semibold text-slate-700">
            Conversations
          </div>
          <div className="flex-1 overflow-y-auto">
            {loadingList ? (
              <p className="p-4 text-sm text-slate-500">Loading…</p>
            ) : sorted.length === 0 ? (
              <p className="p-4 text-sm text-slate-500">
                No conversations yet. Your inbox stays empty until someone contacts you.
              </p>
            ) : (
              sorted.map((c) => (
                <button
                  key={c.id}
                  type="button"
                  onClick={() => openConversation(c.id)}
                  className={`w-full border-b border-slate-100 px-4 py-3 text-left transition hover:bg-white ${
                    activeId === c.id ? "bg-white ring-1 ring-inset ring-blue-200" : ""
                  }`}
                >
                  <div className="flex items-start justify-between gap-2">
                    <div className="min-w-0">
                      <p className="truncate font-semibold text-slate-900">{threadTitle(c)}</p>
                      {(c.isPinned || c.isSupportThread) && (
                        <span className="text-[10px] font-bold uppercase tracking-wide text-blue-600">
                          {c.isSupportThread ? "Official support" : "Pinned"}
                        </span>
                      )}
                    </div>
                    <div className="flex shrink-0 flex-col items-end gap-1">
                      {c.unreadCount > 0 && (
                        <span className="rounded-full bg-blue-600 px-2 py-0.5 text-[10px] font-bold text-white">
                          {c.unreadCount}
                        </span>
                      )}
                      {c.hasUnreadOverOneHour && (
                        <span className="rounded-full border border-red-200 bg-red-50 px-2 py-0.5 text-[10px] font-semibold text-red-700">
                          Unread &gt; 1 hr
                        </span>
                      )}
                    </div>
                  </div>
                  <p className="mt-1 truncate text-xs text-slate-500">{c.lastMessagePreview}</p>
                  <p className="mt-0.5 text-[10px] text-slate-400">{formatTime(c.lastMessageAt)}</p>
                </button>
              ))
            )}
          </div>
        </aside>

        <section className="flex min-w-0 flex-1 flex-col">
          {!activeId ? (
            <div className="flex flex-1 items-center justify-center p-6 text-center text-slate-500">
              Select a conversation to read and reply.
            </div>
          ) : (
            <>
              <div className="border-b border-slate-200 px-4 py-4 sm:px-6">
                <h2 className="font-semibold text-slate-900">{threadTitle(activeMeta)}</h2>
                {activeMeta?.otherRole && (
                  <p className="text-xs capitalize text-slate-500">{activeMeta.otherRole}</p>
                )}
              </div>
              <div className="flex-1 space-y-3 overflow-y-auto px-4 py-4 sm:px-6">
                {loadingThread ? (
                  <p className="text-sm text-slate-500">Loading messages…</p>
                ) : displayMessages.length === 0 ? (
                  <p className="text-sm text-slate-500">No messages yet. Say hello!</p>
                ) : (
                  displayMessages.map((m) => (
                    <div
                      key={m.id ?? `${m.createdAt}-${m.content}`}
                      className={`max-w-[85%] rounded-2xl px-4 py-2 text-sm ${
                        m.isPinned
                          ? "mx-auto w-full max-w-none border border-blue-100 bg-blue-50 text-slate-800"
                          : m.isMine
                            ? "ml-auto bg-blue-600 text-white"
                            : "bg-slate-100 text-slate-800"
                      }`}
                    >
                      {m.isPinned && (
                        <p className="mb-1 text-[10px] font-bold uppercase tracking-wide text-blue-700">
                          Pinned
                        </p>
                      )}
                      <p>{m.content}</p>
                      <p
                        className={`mt-1 text-[10px] ${
                          m.isMine && !m.isPinned ? "text-blue-100" : "text-slate-400"
                        }`}
                      >
                        {formatTime(m.createdAt)}
                      </p>
                    </div>
                  ))
                )}
              </div>
              <form onSubmit={handleSend} className="border-t border-slate-200 p-4">
                {error && <p className="mb-2 text-sm text-red-600">{error}</p>}
                {!canSendMessage && coldMessagingRestricted && (
                  <p className="mb-2 rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-900">
                    {coldLimitMessage ||
                      "You can only send one message until your connection request is accepted."}
                  </p>
                )}
                {canSendMessage && coldMessagingRestricted && (
                  <p className="mb-2 text-xs text-slate-500">
                    Cold outreach: you may send one message until the other person accepts your
                    connection.
                  </p>
                )}
                <div className="flex gap-2">
                  <input
                    type="text"
                    value={draft}
                    onChange={(e) => setDraft(e.target.value)}
                    placeholder={
                      canSendMessage ? "Write a message…" : "Messaging locked until connection accepted"
                    }
                    disabled={!canSendMessage}
                    className="flex-1 rounded-xl border border-slate-300 px-4 py-2 disabled:bg-slate-100 disabled:text-slate-400"
                  />
                  <button
                    type="submit"
                    disabled={sending || !draft.trim() || !canSendMessage}
                    className="rounded-xl bg-blue-600 px-5 py-2 font-semibold text-white hover:bg-blue-500 disabled:bg-slate-400"
                  >
                    Send
                  </button>
                </div>
              </form>
            </>
          )}
        </section>
      </div>
    </>
  );
}
