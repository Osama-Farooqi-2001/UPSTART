import { useState, useEffect } from "react";
import { fetchDashboardStats } from "../../src/api/dashboardApi";

const DEFAULT_STATS = {
  activeUsers: 0,
  inactiveUsers: 0,
  totalUsers: 0,
  pendingVerifications: 0,
  verifiedProviders: 0,
  totalMentors: 0,
  totalVendors: 0,
  totalEntrepreneurs: 0,
  totalMarketing: 0,
  totalCouriers: 0,
  totalBookings: 0,
  totalNotifications: 0,
  totalBookmarks: 0,
  myBookings: 0,
  availableMentors: 0,
  availableVendors: 0,
  pendingBookings: 0,
  completedSessions: 0,
  myServices: 0,
  averageRating: 0,
  unreadNotifications: 0,
  favoritesCount: 0,
};

export function useDashboardStats() {
  const [stats, setStats] = useState(DEFAULT_STATS);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let cancelled = false;

    fetchDashboardStats()
      .then((data) => {
        if (!cancelled) {
          setStats({ ...DEFAULT_STATS, ...data });
          setError("");
        }
      })
      .catch(() => {
        if (!cancelled) {
          setStats(DEFAULT_STATS);
          setError("Unable to load live dashboard stats.");
        }
      })
      .finally(() => {
        if (!cancelled)
        {
          setLoading(false);
        }
      });

    return () => {
      cancelled = true;
    };
  }, []);

  return { stats, loading, error };
}
