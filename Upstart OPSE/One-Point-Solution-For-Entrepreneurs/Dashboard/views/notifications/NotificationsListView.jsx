import React, { useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import NotificationDetailModal from "../../components/notifications/NotificationDetailModal";
import { useNotifications } from "../../hooks/useNotifications";

function formatTime(value) {
  if (!value)
  {
    return "";
  }
  const date = new Date(value);
  if (Number.isNaN(date.getTime()))
  {
    return value;
  }
  return date.toLocaleString();
}

export default function NotificationsListView({ onNavigate }) {
  const { items, loading, selected, openNotification, closeNotification, refresh } = useNotifications();
  const [filter, setFilter] = useState("all");

  const filtered = items.filter((n) => {
    if (filter === "unread")
    {
      return !n.isRead;
    }
    if (filter === "read")
    {
      return n.isRead;
    }
    return true;
  });

  return (
    <>
      <PageHeader title="Notifications" icon="🔔" />
      <div className="flex flex-wrap gap-2 mb-4">
        {["all", "unread", "read"].map((f) => (
          <button
            key={f}
            type="button"
            onClick={() => setFilter(f)}
            className={`px-3 py-1.5 rounded-full text-sm font-medium capitalize ${
              filter === f ? "bg-blue-600 text-white" : "bg-white border border-slate-200 text-slate-600"
            }`}
          >
            {f}
          </button>
        ))}
        <button
          type="button"
          onClick={refresh}
          className="ml-auto text-sm text-blue-600 hover:underline"
        >
          Refresh
        </button>
      </div>

      {loading ? (
        <div className="text-center py-12 text-slate-500">Loading notifications...</div>
      ) : filtered.length === 0 ? (
        <div className="bg-white rounded-xl border border-dashed border-slate-300 p-10 text-center text-slate-500">
          No notifications yet.
        </div>
      ) : (
        <div className="space-y-3">
          {filtered.map((notification) => (
            <button
              key={notification.id}
              type="button"
              onClick={() => openNotification(notification)}
              className={`w-full text-left bg-white rounded-xl shadow-sm p-5 border-l-4 transition hover:shadow-md ${
                notification.isRead ? "border-slate-300 opacity-90" : "border-blue-500"
              }`}
            >
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="font-semibold text-slate-900">
                    {notification.title ?? notification.subject ?? "Notification"}
                  </p>
                  <p className="text-slate-600 text-sm mt-1 line-clamp-2">
                    {notification.message ?? notification.body ?? notification.content}
                  </p>
                  <p className="text-slate-400 text-xs mt-2">{formatTime(notification.createdAt)}</p>
                </div>
                {!notification.isRead && (
                  <span className="shrink-0 w-2.5 h-2.5 rounded-full bg-blue-500 mt-1" />
                )}
              </div>
            </button>
          ))}
        </div>
      )}

      <NotificationDetailModal
        notification={selected}
        onClose={closeNotification}
        onNavigate={onNavigate}
      />
    </>
  );
}
