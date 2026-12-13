import React, { useMemo, useState } from "react";
import { sendYutaMessage } from "../../../src/api/yutaApi";
import { getApiErrorMessage } from "../../../src/api/authApi";
import { isAdminRole, normalizeRole } from "../../constants/roles";

const SOURCE_KINDS = new Set(["Match", "Passage", "Help"]);
const MAX_SOURCES_SHOWN = 4;

const SOURCE_LABELS = {
  Profile: "Profile",
  Product: "Product",
  Service: "Service",
  Help: "Help",
};

/** Plain-text only — never interpret model output as HTML. */
function SafeText({ text }) {
  return <>{String(text ?? "")}</>;
}

function citedSources(sources) {
  if (!Array.isArray(sources))
  {
    return [];
  }
  return sources
    .filter((s) => SOURCE_KINDS.has(s?.kind))
    .slice(0, MAX_SOURCES_SHOWN)
    .map((s, i) => ({
      key: `${s.sourceType || s.kind}-${s.recordId || i}`,
      label: SOURCE_LABELS[s.sourceType] || (s.kind === "Match" ? "Profile" : s.kind),
      title: String(s.title || s.summary || "").slice(0, 80),
    }))
    .filter((s) => s.title);
}

function Sources({ items }) {
  if (!items?.length)
  {
    return null;
  }
  return (
    <div className="mt-2 border-t border-slate-200 pt-2 text-xs text-slate-500">
      <p className="mb-1 font-semibold">Sources</p>
      <ul className="space-y-0.5">
        {items.map((s) => (
          <li key={s.key}>
            <span className="font-medium text-slate-600">{s.label}:</span> <SafeText text={s.title} />
          </li>
        ))}
      </ul>
    </div>
  );
}

export default function YutaChatDrawer({ role, isSuperAdmin }) {
  const [open, setOpen] = useState(false);
  const [input, setInput] = useState("");
  const [messages, setMessages] = useState([]);
  const [busy, setBusy] = useState(false);

  const displayRole = useMemo(() => {
    if (isAdminRole(role, isSuperAdmin))
    {
      return "Admin";
    }
    return normalizeRole(role) || role || "User";
  }, [role, isSuperAdmin]);

  const send = async (e) => {
    e?.preventDefault?.();
    const text = input.trim();
    if (!text || busy)
    {
      return;
    }

    // Blocked policy replies stay out of the history sent back to the server.
    const history = messages
      .filter((m) => m.role === "user" || (m.role === "assistant" && !m.blocked))
      .map((m) => ({ role: m.role, content: m.content }));
    const userMsg = { id: `u-${Date.now()}`, role: "user", content: text };
    setMessages((prev) => [...prev, userMsg]);
    setInput("");

    setBusy(true);
    try {
      // Role is NOT sent for authorization — server resolves from JWT.
      const data = await sendYutaMessage({ message: text, history });
      if (data.blocked && data.warning && data.warning !== data.reply) {
        setMessages((prev) => [
          ...prev,
          { id: `sw-${Date.now()}`, role: "warning", content: String(data.warning) },
        ]);
      }
      setMessages((prev) => [
        ...prev,
        {
          id: `a-${Date.now()}`,
          role: data.blocked ? "warning" : "assistant",
          blocked: Boolean(data.blocked),
          content: String(data.reply || (data.blocked ? "Blocked." : "No reply.")),
          sources: data.blocked ? [] : citedSources(data.sources),
          degraded: Boolean(data.degraded),
        },
      ]);
    } catch (err) {
      setMessages((prev) => [
        ...prev,
        {
          id: `err-${Date.now()}`,
          role: "assistant",
          content: getApiErrorMessage(err, "Unavailable. Try again."),
        },
      ]);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <button
        type="button"
        onClick={() => setOpen(true)}
        className="fixed bottom-6 right-6 z-40 flex h-14 w-14 items-center justify-center rounded-full bg-blue-600 text-lg font-bold text-white shadow-lg hover:bg-blue-500"
        aria-label="Open Yuta assistant"
      >
        AI
      </button>

      {open && (
        <>
          <button
            type="button"
            className="fixed inset-0 z-40 bg-slate-900/40"
            aria-label="Close drawer"
            onClick={() => setOpen(false)}
          />
          <aside className="fixed inset-y-0 right-0 z-50 flex w-full max-w-md flex-col border-l border-slate-200 bg-white shadow-2xl">
            <header className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
              <div>
                <h2 className="font-bold text-slate-900">Yuta</h2>
                <p className="text-xs text-slate-500">Role: {displayRole}</p>
              </div>
              <button
                type="button"
                onClick={() => setOpen(false)}
                className="rounded-lg px-2 py-1 text-slate-500 hover:bg-slate-100"
              >
                ✕
              </button>
            </header>

            <div className="flex-1 space-y-3 overflow-y-auto px-4 py-4">
              {messages.map((m) => (
                <div
                  key={m.id}
                  className={
                    m.role === "user"
                      ? "ml-8 rounded-2xl bg-blue-600 px-3 py-2 text-sm text-white whitespace-pre-wrap break-words"
                      : m.role === "warning"
                        ? "rounded-xl border border-amber-200 bg-amber-50 px-3 py-2 text-xs text-amber-900 whitespace-pre-wrap break-words"
                        : "mr-8 rounded-2xl bg-slate-100 px-3 py-2 text-sm text-slate-800 whitespace-pre-wrap break-words"
                  }
                >
                  <SafeText text={m.content} />
                  {m.role === "assistant" && <Sources items={m.sources} />}
                  {m.role === "assistant" && m.degraded && (
                    <p className="mt-1 text-[11px] text-slate-400">AI phrasing unavailable — showing matched records directly.</p>
                  )}
                </div>
              ))}
              {busy && (
                <div className="mr-8 rounded-2xl bg-slate-50 px-3 py-2 text-xs text-slate-500">
                  Thinking…
                </div>
              )}
            </div>

            <form onSubmit={send} className="border-t border-slate-200 p-4">
              <div className="flex gap-2">
                <input
                  value={input}
                  onChange={(e) => setInput(e.target.value)}
                  placeholder="Ask Yuta…"
                  maxLength={1000}
                  disabled={busy}
                  className="flex-1 rounded-xl border border-slate-300 px-3 py-2 text-sm disabled:bg-slate-50"
                />
                <button
                  type="submit"
                  disabled={busy || !input.trim()}
                  className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white disabled:bg-slate-400"
                >
                  Send
                </button>
              </div>
            </form>
          </aside>
        </>
      )}
    </>
  );
}
