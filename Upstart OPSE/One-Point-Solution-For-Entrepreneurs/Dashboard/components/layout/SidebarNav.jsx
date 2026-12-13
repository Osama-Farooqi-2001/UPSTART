import React from "react";
import { AppIcon } from "../../../src/components/ui/icons";

export default function SidebarNav({
  navSections,
  openSection,
  onToggleSection,
  onNavigate,
  unreadNotifications = 0,
  favoritesCount = 0,
}) {
  return (
    <nav className="flex-1 overflow-y-auto px-4 py-6 space-y-1">
      {navSections.map((section) => (
        <div key={section.label}>
          {section.children === null ? (
            <button
              type="button"
              onClick={() => onNavigate(section.path)}
              className="w-full text-left rounded-2xl px-4 py-3 flex items-center gap-3 text-sm hover:bg-slate-800 transition"
            >
              <AppIcon name={section.icon} size={18} className="text-slate-300 shrink-0" />
              <span className="flex-1">{section.label}</span>
            </button>
          ) : (
            <button
              type="button"
              onClick={() => onToggleSection(section.label)}
              className="w-full text-left rounded-2xl px-4 py-3 flex items-center gap-3 text-sm hover:bg-slate-800 transition"
            >
              <AppIcon name={section.icon} size={18} className="text-slate-300 shrink-0" />
              <span className="flex-1 relative">
                {section.label}
                {section.label === "Notifications" && unreadNotifications > 0 && (
                  <span className="absolute -top-2 -right-6 flex items-center justify-center w-6 h-6 bg-red-500 text-white text-xs font-bold rounded-full animate-pulse">
                    {unreadNotifications}
                  </span>
                )}
                {section.label === "Favorites" && favoritesCount > 0 && (
                  <span className="absolute -top-2 -right-6 flex items-center justify-center w-6 h-6 bg-amber-500 text-white text-xs font-bold rounded-full">
                    {favoritesCount}
                  </span>
                )}
              </span>
              <AppIcon
                name="ChevronDown"
                size={14}
                className={`text-slate-400 transition-transform duration-300 ${
                  openSection === section.label ? "rotate-180" : ""
                }`}
              />
            </button>
          )}

          {section.children && openSection === section.label && (
            <div className="ml-4 mt-1 mb-1 space-y-0.5 border-l border-slate-700 pl-3">
              {section.children.map((child) => (
                <button
                  type="button"
                  key={child.label}
                  onClick={() => onNavigate(child.path)}
                  className="w-full text-left rounded-xl px-3 py-2 text-sm text-slate-400 hover:text-white hover:bg-slate-800 transition"
                >
                  {child.label}
                </button>
              ))}
            </div>
          )}
        </div>
      ))}
    </nav>
  );
}
