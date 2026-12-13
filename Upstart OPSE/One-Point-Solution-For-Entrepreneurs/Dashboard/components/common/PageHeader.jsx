import React from "react";

export default function PageHeader({ title, icon, subtitle }) {
  return (
    <div className="mb-8">
      <h2 className="text-3xl font-bold text-slate-900 flex items-center gap-3">
        <span>{icon}</span>
        {title}
      </h2>
      <p className="text-slate-600 mt-2">
        {subtitle ?? `Manage and view ${title.toLowerCase()}`}
      </p>
    </div>
  );
}
