import React from "react";
import BrandMark from "../../../src/components/ui/BrandMark";
import { AppIcon } from "../../../src/components/ui/icons";

export default function SidebarHeader({ isAdmin = false }) {
  return (
    <div className={`px-6 py-6 border-b ${isAdmin ? "border-indigo-800/50" : "border-slate-700"}`}>
      <p className={`text-sm uppercase tracking-[0.2em] ${isAdmin ? "text-indigo-300" : "text-slate-400"}`}>
        {isAdmin ? "Admin" : "Upstart"}
      </p>
      <div className="mt-6 flex items-center gap-3">
        {isAdmin ? (
          <div className="w-11 h-11 rounded-2xl flex items-center justify-center bg-indigo-500/20 text-indigo-200 ring-1 ring-indigo-400/30">
            <AppIcon name="Settings" size={22} />
          </div>
        ) : (
          <BrandMark size="md" tone="light" className="w-11 h-11" />
        )}
        <div>
          <p className={`text-xs uppercase tracking-[0.2em] ${isAdmin ? "text-indigo-300" : "text-slate-400"}`}>
            {isAdmin ? "Control Panel" : "UPSTART"}
          </p>
          <h1 className="text-xl font-bold">{isAdmin ? "Admin Console" : "Enterprise Hub"}</h1>
        </div>
      </div>
    </div>
  );
}
