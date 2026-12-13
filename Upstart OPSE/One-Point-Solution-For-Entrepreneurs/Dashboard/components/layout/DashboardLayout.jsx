import React, { useEffect, useState } from "react";
import { Menu, X } from "lucide-react";
import SidebarHeader from "./SidebarHeader";
import SidebarNav from "./SidebarNav";
import SidebarUserPanel from "./SidebarUserPanel";
import { isAdminRole } from "../../constants/roles";
import YutaChatDrawer from "../ai/YutaChatDrawer";

export default function DashboardLayout({
  auth,
  navSections,
  openSection,
  onToggleSection,
  onNavigate,
  unreadNotifications,
  favoritesCount = 0,
  children,
}) {
  const isAdmin = isAdminRole(auth.role, auth.isSuperAdmin);
  const [sidebarOpen, setSidebarOpen] = useState(false);

  useEffect(() => {
    if (!sidebarOpen) return undefined;
    const onKey = (e) => {
      if (e.key === "Escape") setSidebarOpen(false);
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [sidebarOpen]);

  const handleNavigate = (...args) => {
    setSidebarOpen(false);
    onNavigate?.(...args);
  };

  const asideClass = isAdmin
    ? "bg-gradient-to-b from-slate-950 via-slate-900 to-indigo-950 text-slate-100 border-r border-indigo-900/40"
    : "bg-slate-900 text-slate-100";

  const sidebarBody = (
    <>
      <SidebarHeader isAdmin={isAdmin} />
      <SidebarNav
        navSections={navSections}
        openSection={openSection}
        onToggleSection={onToggleSection}
        onNavigate={handleNavigate}
        unreadNotifications={unreadNotifications}
        favoritesCount={favoritesCount}
        isAdmin={isAdmin}
      />
      <SidebarUserPanel
        username={auth.username}
        role={auth.role}
        isSuperAdmin={auth.isSuperAdmin}
        roleLoading={auth.roleLoading}
        onLogout={auth.handleLogout}
        isAdmin={isAdmin}
      />
    </>
  );

  return (
    <div className={`min-h-screen ${isAdmin ? "bg-slate-200" : "bg-slate-100"} text-slate-900`}>
      {/* Mobile top bar */}
      <div className="md:hidden sticky top-0 z-30 flex items-center gap-3 px-4 py-3 bg-slate-900 text-white border-b border-slate-800">
        <button
          type="button"
          aria-label="Open menu"
          onClick={() => setSidebarOpen(true)}
          className="rounded-lg p-2 hover:bg-slate-800"
        >
          <Menu className="h-5 w-5" />
        </button>
        <span className="font-semibold tracking-wide">Upstart</span>
      </div>

      <div className="flex min-h-screen md:min-h-[calc(100vh)]">
        {/* Desktop sidebar */}
        <aside className={`hidden md:flex w-72 flex-col ${asideClass}`}>{sidebarBody}</aside>

        {/* Mobile drawer */}
        {sidebarOpen && (
          <div className="md:hidden fixed inset-0 z-40">
            <button
              type="button"
              aria-label="Close menu backdrop"
              className="absolute inset-0 bg-slate-900/50"
              onClick={() => setSidebarOpen(false)}
            />
            <aside
              className={`absolute inset-y-0 left-0 w-72 max-w-[85vw] flex flex-col shadow-2xl ${asideClass}`}
            >
              <div className="flex justify-end p-2">
                <button
                  type="button"
                  aria-label="Close menu"
                  onClick={() => setSidebarOpen(false)}
                  className="rounded-lg p-2 hover:bg-white/10"
                >
                  <X className="h-5 w-5" />
                </button>
              </div>
              {sidebarBody}
            </aside>
          </div>
        )}

        <main className={`flex-1 overflow-y-auto px-4 py-6 md:px-8 md:py-8 ${isAdmin ? "bg-slate-200/80" : ""}`}>
          {children}
        </main>
      </div>
      <YutaChatDrawer role={auth.role} isSuperAdmin={auth.isSuperAdmin} />
    </div>
  );
}
