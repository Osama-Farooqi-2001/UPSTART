import React from "react";

export default function SidebarUserPanel({
  username,
  role,
  isSuperAdmin,
  roleLoading,
  onLogout,
}) {
  return (
    <div className="px-6 py-5 border-t border-slate-700">
      <div className="text-xs uppercase text-slate-500 tracking-[0.2em] mb-3">Your Access</div>
      <div className="rounded-3xl bg-slate-800 p-4">
        <p className="text-sm text-slate-300">{isSuperAdmin ? "Super Admin" : "User"}</p>
        <p className="mt-2 text-white font-semibold">{username}</p>
        <p className="mt-1 text-slate-400 text-sm">
          Role:{" "}
          {roleLoading ? (
            <span className="text-slate-500 italic">fetching...</span>
          ) : (
            <span className="text-white font-semibold">{role}</span>
          )}
        </p>
      </div>
      <button
        onClick={onLogout}
        className="mt-5 w-full rounded-2xl bg-rose-500 px-4 py-2 text-sm font-semibold text-white hover:bg-rose-600 transition"
      >
        Logout
      </button>
    </div>
  );
}
