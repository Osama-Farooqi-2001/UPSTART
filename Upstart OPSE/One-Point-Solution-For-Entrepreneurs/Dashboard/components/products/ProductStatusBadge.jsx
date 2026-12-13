import React from "react";

const STATUS_STYLES = {
  Draft: "bg-slate-100 text-slate-700",
  PendingApproval: "bg-amber-100 text-amber-800",
  Approved: "bg-sky-100 text-sky-800",
  Published: "bg-emerald-100 text-emerald-800",
  Rejected: "bg-red-100 text-red-700",
  Inactive: "bg-slate-200 text-slate-600",
  Archived: "bg-orange-100 text-orange-800",
  Deleted: "bg-red-50 text-red-500",
  Active: "bg-emerald-100 text-emerald-800",
};

const APPROVAL_STYLES = {
  Draft: "bg-slate-100 text-slate-700",
  PendingApproval: "bg-amber-100 text-amber-800",
  Approved: "bg-emerald-100 text-emerald-800",
  Rejected: "bg-red-100 text-red-700",
};

function labelize(value) {
  if (!value) return "—";
  return String(value).replace(/([a-z])([A-Z])/g, "$1 $2");
}

export default function ProductStatusBadge({ status, approvalStatus, kind = "status" }) {
  const value = kind === "approval" ? approvalStatus ?? status : status;
  const styles =
    kind === "approval"
      ? APPROVAL_STYLES[value] || "bg-slate-100 text-slate-700"
      : STATUS_STYLES[value] || "bg-slate-100 text-slate-700";

  return (
    <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-medium ${styles}`}>
      {labelize(value)}
    </span>
  );
}
