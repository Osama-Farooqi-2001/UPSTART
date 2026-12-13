import React, { useMemo } from "react";
import { useDashboardAuth } from "./hooks/useDashboardAuth";
import { useDashboardNavigation } from "./hooks/useDashboardNavigation";
import { useDashboardStats } from "./hooks/useDashboardStats";
import { useNotifications } from "./hooks/useNotifications";
import { getNavSectionsForRole } from "./constants/navigation";
import { DashboardNavigationProvider } from "./context/DashboardNavigationContext";
import { BookmarksProvider, useBookmarksContext } from "./context/BookmarksContext";
import DashboardLayout from "./components/layout/DashboardLayout";
import DashboardContentRouter from "./views/DashboardContentRouter";

function DashboardInner() {
  const auth = useDashboardAuth();
  const navigation = useDashboardNavigation();
  const { stats, loading: statsLoading } = useDashboardStats();
  const { unreadCount } = useNotifications();
  const { count: favoritesCount } = useBookmarksContext();

  const mergedStats = useMemo(
    () => ({
      ...stats,
      unreadNotifications: unreadCount,
      favoritesCount: favoritesCount || stats.favoritesCount,
    }),
    [stats, unreadCount, favoritesCount]
  );

  const navSections = useMemo(
    () =>
      getNavSectionsForRole(
        auth.role,
        auth.isSuperAdmin,
        auth.hasPermission,
        favoritesCount
      ),
    [auth.role, auth.isSuperAdmin, auth.hasPermission, favoritesCount]
  );

  if (!auth.token)
  {
    return null;
  }

  return (
    <DashboardNavigationProvider value={navigation}>
      <DashboardLayout
        auth={auth}
        navSections={navSections}
        openSection={navigation.openSection}
        onToggleSection={navigation.toggleSection}
        onNavigate={navigation.handleNavigate}
        unreadNotifications={unreadCount}
        favoritesCount={favoritesCount}
      >
        <DashboardContentRouter
          currentView={navigation.currentView}
          viewParams={navigation.viewParams}
          auth={auth}
          stats={mergedStats}
          statsLoading={statsLoading}
          onNavigate={navigation.handleNavigate}
          navigateToView={navigation.navigateToView}
          canAccessView={auth.canAccessView}
        />
      </DashboardLayout>
    </DashboardNavigationProvider>
  );
}

export default function Dashboard() {
  return (
    <BookmarksProvider>
      <DashboardInner />
    </BookmarksProvider>
  );
}
