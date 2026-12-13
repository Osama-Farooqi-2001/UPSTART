import React from "react";

export default function NotificationDetailModal({ notification, onClose, onNavigate }) {
  if (!notification)
  {
    return null;
  }

  const actionUrl = notification.actionUrl ?? notification.linkUrl;
  const isInternal = actionUrl?.startsWith("/");

  const handleAction = () => {
    if (!actionUrl)
    {
      return;
    }
    if (isInternal && onNavigate) {
      onNavigate(actionUrl);
      onClose();
      return;
    }
    window.open(actionUrl, "_blank", "noopener,noreferrer");
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/50 backdrop-blur-sm">
      <div className="bg-white rounded-2xl shadow-2xl max-w-lg w-full overflow-hidden">
        <div className="px-6 py-5 border-b border-slate-100 flex items-start justify-between gap-4">
          <div>
            <p className="text-xs uppercase tracking-wide text-blue-600 font-semibold">
              {notification.type ?? "Notification"}
            </p>
            <h2 className="text-xl font-bold text-slate-900 mt-1">
              {notification.title ?? notification.subject ?? "Message"}
            </h2>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="w-8 h-8 rounded-full hover:bg-slate-100 text-slate-500"
          >
            ✕
          </button>
        </div>
        <div className="px-6 py-5 space-y-4">
          <p className="text-slate-700 whitespace-pre-wrap leading-relaxed">
            {notification.message ?? notification.body ?? notification.content}
          </p>
          {notification.createdAt && (
            <p className="text-xs text-slate-400">
              {new Date(notification.createdAt).toLocaleString()}
            </p>
          )}
          {actionUrl && (
            <button
              type="button"
              onClick={handleAction}
              className="w-full py-2.5 rounded-xl bg-blue-600 text-white font-semibold hover:bg-blue-500 transition"
            >
              {notification.actionLabel ?? (isInternal ? "Open" : "Visit Link")}
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
