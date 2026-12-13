import { useState, useEffect, useCallback } from "react";
import {
  fetchNotifications,
  fetchUnreadCount,
  markNotificationRead,
} from "../../src/api/notificationsApi";

export function useNotifications() {
  const [items, setItems] = useState([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [selected, setSelected] = useState(null);

  const refresh = useCallback(async () => {
    setLoading(true);
    try {
      const [listResult, count] = await Promise.all([
        fetchNotifications(),
        fetchUnreadCount(),
      ]);
      const list = Array.isArray(listResult) ? listResult : listResult?.items ?? [];
      setItems(list);
      setUnreadCount(
        typeof listResult === "object" && listResult?.unreadCount != null
          ? listResult.unreadCount
          : typeof count === "number"
            ? count
            : Number(count) || 0
      );
    } catch {
      setItems([]);
      setUnreadCount(0);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    refresh();
  }, [refresh]);

  const openNotification = useCallback(async (notification) => {
    setSelected(notification);
    if (!notification?.isRead && notification?.id) {
      try {
        await markNotificationRead(notification.id);
        setItems((prev) =>
          prev.map((n) =>
            String(n.id) === String(notification.id) ? { ...n, isRead: true } : n
          )
        );
        setUnreadCount((c) => Math.max(0, c - 1));
      } catch {
        /* still show detail */
      }
    }
  }, []);

  const closeNotification = useCallback(() => setSelected(null), []);

  return {
    items,
    unreadCount,
    loading,
    selected,
    refresh,
    openNotification,
    closeNotification,
  };
}
