import React from "react";
import AppIcon from "../../src/components/ui/AppIcon";

function fmt(value, fallback = "0") {
  if (value === null || value === undefined)
  {
    return fallback;
  }
  if (typeof value === "number")
  {
    return value.toLocaleString();
  }
  return String(value);
}

function RoleRow({ label, icon, count, total, tone }) {
  const pct = total > 0 ? Math.round((count / total) * 100) : 0;
  return (
    <div>
      <div className="mb-1.5 flex items-baseline justify-between gap-3">
        <span className="inline-flex min-w-0 items-center gap-2 text-sm font-medium text-slate-700">
          <AppIcon name={icon} size="xs" className="shrink-0 text-slate-400" />
          <span className="truncate">{label}</span>
        </span>
        <span className="shrink-0 text-sm tabular-nums text-slate-500">
          {fmt(count)}
          <span className="ml-1 text-slate-400">· {pct}%</span>
        </span>
      </div>
      <div className="h-1.5 overflow-hidden rounded-full bg-slate-100">
        <div
          className={`h-full rounded-full transition-[width] duration-700 ease-out ${tone}`}
          style={{ width: `${Math.max(pct, pct > 0 ? 4 : 0)}%` }}
        />
      </div>
    </div>
  );
}

const ROLE_ROWS = [
  { label: "Entrepreneurs", key: "totalEntrepreneurs", icon: "rocket", tone: "bg-[#080c1b]" },
  { label: "Mentors", key: "totalMentors", icon: "graduation-cap", tone: "bg-slate-700" },
  { label: "Vendors", key: "totalVendors", icon: "store", tone: "bg-blue-600" },
  { label: "Marketing", key: "totalMarketing", icon: "megaphone", tone: "bg-slate-500" },
  { label: "Couriers", key: "totalCouriers", icon: "truck", tone: "bg-slate-300" },
];

const QUICK_LINKS = [
  { title: "Users", desc: "Directory & roles", path: "/users", icon: "users" },
  {
    title: "Verifications",
    desc: "Approve providers",
    path: "/verification/approvals",
    icon: "shield-check",
  },
  { title: "Broadcast", desc: "Send a notice", path: "/notifications/send", icon: "bell" },
  { title: "Reports", desc: "Platform activity", path: "/reports/users", icon: "trending-up" },
];

function Panel({ children, className = "" }) {
  return (
    <section
      className={`rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6 ${className}`}
    >
      {children}
    </section>
  );
}

export default function AdminDashboardHomeView({ auth, stats, onNavigate }) {
  const s = stats ?? {};
  const activeUsers = s.activeUsers ?? s.totalUsers ?? 0;
  const pending = s.pendingVerifications ?? 0;
  const roleTotal = ROLE_ROWS.reduce((sum, row) => sum + (s[row.key] ?? 0), 0);

  const hour = new Date().getHours();
  const greeting =
    hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";

  return (
    <div className="mx-auto w-full max-w-7xl space-y-5 pb-8 sm:space-y-6">
      <header className="flex flex-col gap-4 border-b border-slate-200 pb-5 md:flex-row md:items-end md:justify-between">
        <div className="min-w-0">
          <p className="text-[10px] font-semibold uppercase tracking-[0.18em] text-blue-700 sm:text-[11px]">
            Live platform pulse
          </p>
          <h2 className="mt-1.5 break-words text-2xl font-semibold tracking-tight text-slate-950 sm:text-3xl">
            {greeting}, {auth.username}
          </h2>
          <p className="mt-2 max-w-2xl text-sm leading-relaxed text-slate-500">
            People, verifications, and movement across Upstart — in one workspace view.
          </p>
        </div>

        <div className="grid grid-cols-2 gap-6 sm:flex sm:items-center sm:gap-8 sm:text-right">
          <button
            type="button"
            onClick={() => onNavigate?.("/users")}
            className="text-left sm:text-right"
          >
            <p className="inline-flex items-center gap-1.5 text-[10px] font-semibold uppercase tracking-wide text-slate-400 sm:text-[11px]">
              <AppIcon name="users" size="xs" className="text-slate-400" />
              Active users
            </p>
            <p className="mt-0.5 text-2xl font-semibold tabular-nums tracking-tight text-slate-900 sm:text-3xl">
              {fmt(activeUsers)}
            </p>
          </button>
          <div className="hidden h-12 w-px bg-slate-200 sm:block" aria-hidden="true" />
          <button
            type="button"
            onClick={() => onNavigate?.("/users?verificationStatus=Pending")}
            className="text-left sm:text-right"
          >
            <p className="inline-flex items-center gap-1.5 text-[10px] font-semibold uppercase tracking-wide text-slate-400 sm:text-[11px]">
              <AppIcon name="shield-check" size="xs" className="text-slate-400" />
              In queue
            </p>
            <p className="mt-0.5 text-2xl font-semibold tabular-nums tracking-tight text-blue-700 sm:text-3xl">
              {fmt(pending)}
            </p>
          </button>
        </div>
      </header>

      <section className="relative overflow-hidden rounded-2xl bg-[#080c1b] text-white">
        <div
          className="pointer-events-none absolute inset-0 opacity-40"
          style={{
            background:
              "radial-gradient(600px 280px at 15% 20%, rgba(37,99,235,0.45), transparent 60%)",
          }}
          aria-hidden="true"
        />
        <div className="relative flex flex-col gap-6 p-5 sm:p-6 lg:flex-row lg:items-end lg:justify-between lg:p-8">
          <div className="min-w-0 max-w-xl">
            <p className="inline-flex items-center gap-2 text-[11px] font-semibold uppercase tracking-[0.18em] text-blue-300">
              <AppIcon name="shield-check" size="xs" className="text-blue-300" />
              Attention
            </p>
            <h3 className="mt-3 text-xl font-semibold tracking-tight sm:text-2xl lg:text-3xl">
              {pending > 0
                ? `${fmt(pending)} verification${pending === 1 ? "" : "s"} waiting on you`
                : "Verification queue is clear"}
            </h3>
            <p className="mt-3 text-sm leading-relaxed text-slate-300">
              {pending > 0
                ? "Providers stay blocked until an admin reviews their submission."
                : "No pending approvals. New requests will show here first."}
            </p>
          </div>
          <div className="flex flex-col gap-2 sm:flex-row sm:flex-wrap sm:gap-3">
            <button
              type="button"
              onClick={() => onNavigate?.("/verification/approvals")}
              className="w-full rounded-xl bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-blue-500 sm:w-auto"
            >
              Open verification queue
            </button>
            <button
              type="button"
              onClick={() => onNavigate?.("/users")}
              className="w-full rounded-xl border border-white/20 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-white/10 sm:w-auto"
            >
              Browse users
            </button>
          </div>
        </div>
      </section>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12 lg:gap-6">
        <Panel className="lg:col-span-7">
          <div className="mb-5 flex flex-col gap-1 sm:flex-row sm:items-baseline sm:justify-between sm:gap-3">
            <div>
              <h3 className="inline-flex items-center gap-2 text-base font-semibold tracking-tight text-slate-900 sm:text-lg">
                <AppIcon name="layout-dashboard" size="sm" className="text-slate-500" />
                Role mix
              </h3>
              <p className="mt-1 text-sm text-slate-500">
                How the live directory splits across roles
              </p>
            </div>
            <p className="text-sm tabular-nums text-slate-400">{fmt(roleTotal)} total</p>
          </div>
          <div className="space-y-4">
            {ROLE_ROWS.map((row) => {
              const roleName = row.label.replace(/s$/, "");
              const roleQuery =
                row.key === "totalEntrepreneurs"
                  ? "Entrepreneur"
                  : row.key === "totalMentors"
                    ? "Mentor"
                    : row.key === "totalVendors"
                      ? "Vendor"
                      : row.key === "totalMarketing"
                        ? "Marketing"
                        : "Courier";
              return (
                <button
                  key={row.key}
                  type="button"
                  className="block w-full text-left"
                  onClick={() => onNavigate?.(`/users?role=${roleQuery}`)}
                  aria-label={`Open ${roleName} users`}
                >
                  <RoleRow
                    label={row.label}
                    icon={row.icon}
                    count={s[row.key]}
                    total={roleTotal}
                    tone={row.tone}
                  />
                </button>
              );
            })}
          </div>
        </Panel>

        <div className="flex flex-col gap-5 lg:col-span-5 lg:gap-6">
          <Panel>
            <p className="inline-flex items-center gap-2 text-[11px] font-semibold uppercase tracking-[0.16em] text-slate-400">
              <AppIcon name="users" size="xs" className="text-slate-400" />
              Registry
            </p>
            <dl className="mt-4 space-y-4">
              <button
                type="button"
                onClick={() => onNavigate?.("/users")}
                className="flex w-full items-end justify-between gap-3 border-b border-slate-100 pb-3 text-left hover:opacity-80"
              >
                <dt className="text-sm text-slate-500">Registered accounts</dt>
                <dd className="text-2xl font-semibold tabular-nums text-slate-900">
                  {fmt(s.totalUsers)}
                </dd>
              </button>
              <button
                type="button"
                onClick={() => onNavigate?.("/users?verificationStatus=Verified")}
                className="flex w-full items-end justify-between gap-3 border-b border-slate-100 pb-3 text-left hover:opacity-80"
              >
                <dt className="text-sm text-slate-500">Verified users</dt>
                <dd className="text-2xl font-semibold tabular-nums text-blue-700">
                  {fmt(s.verifiedUsers ?? s.verifiedProviders)}
                </dd>
              </button>
              <button
                type="button"
                onClick={() => onNavigate?.("/users?verificationStatus=Rejected")}
                className="flex w-full items-end justify-between gap-3 border-b border-slate-100 pb-3 text-left hover:opacity-80"
              >
                <dt className="text-sm text-slate-500">Rejected users</dt>
                <dd className="text-2xl font-semibold tabular-nums text-red-700">
                  {fmt(s.rejectedUsers)}
                </dd>
              </button>
              <button
                type="button"
                onClick={() => onNavigate?.("/users?verificationStatus=Unverified")}
                className="flex w-full items-end justify-between gap-3 border-b border-slate-100 pb-3 text-left hover:opacity-80"
              >
                <dt className="text-sm text-slate-500">Unverified users</dt>
                <dd className="text-2xl font-semibold tabular-nums text-amber-700">
                  {fmt(s.unverifiedUsers)}
                </dd>
              </button>
              <div className="flex items-end justify-between gap-3">
                <dt className="text-sm text-slate-500">Inactive</dt>
                <dd className="text-2xl font-semibold tabular-nums text-slate-900">
                  {fmt(s.inactiveUsers)}
                </dd>
              </div>
            </dl>
          </Panel>

          <Panel>
            <p className="inline-flex items-center gap-2 text-[11px] font-semibold uppercase tracking-[0.16em] text-slate-400">
              <AppIcon name="calendar" size="xs" className="text-slate-400" />
              Movement
            </p>
            <p className="mt-2 text-3xl font-semibold tabular-nums tracking-tight text-slate-900">
              {fmt(s.totalBookings)}
            </p>
            <p className="mt-1 text-sm text-slate-500">Mentor bookings recorded</p>
            <div className="mt-5 grid grid-cols-2 gap-4 border-t border-slate-100 pt-4">
              <div>
                <p className="inline-flex items-center gap-1.5 text-xs text-slate-400">
                  <AppIcon name="bell" size="xs" className="text-slate-400" />
                  Notifications
                </p>
                <p className="mt-1 text-lg font-semibold tabular-nums text-slate-900">
                  {fmt(s.totalNotifications)}
                </p>
              </div>
              <div>
                <p className="inline-flex items-center gap-1.5 text-xs text-slate-400">
                  <AppIcon name="bookmark" size="xs" className="text-slate-400" />
                  Bookmarks
                </p>
                <p className="mt-1 text-lg font-semibold tabular-nums text-slate-900">
                  {fmt(s.totalBookmarks)}
                </p>
              </div>
            </div>
          </Panel>

          <Panel>
            <h3 className="inline-flex items-center gap-2 text-base font-semibold tracking-tight text-slate-900 sm:text-lg">
              <AppIcon name="rocket" size="sm" className="text-slate-500" />
              Jump in
            </h3>
            <p className="mt-1 text-sm text-slate-500">Direct paths into admin work</p>
            <ul className="mt-4 divide-y divide-slate-200">
              {QUICK_LINKS.map((item) => (
                <li key={item.path}>
                  <button
                    type="button"
                    onClick={() => onNavigate?.(item.path)}
                    className="flex w-full items-center gap-3 py-3 text-left transition hover:text-blue-700"
                  >
                    <AppIcon name={item.icon} size="sm" className="shrink-0 text-slate-500" />
                    <span className="min-w-0 flex-1">
                      <span className="block text-sm font-semibold text-slate-900">{item.title}</span>
                      <span className="block truncate text-xs text-slate-500">{item.desc}</span>
                    </span>
                    <AppIcon name="chevron-right" size="xs" className="shrink-0 text-slate-400" />
                  </button>
                </li>
              ))}
            </ul>

            {(s.unreadNotifications ?? 0) > 0 && (
              <button
                type="button"
                onClick={() => onNavigate?.("/notifications")}
                className="mt-4 inline-flex w-full items-center gap-2 text-left text-sm font-semibold text-blue-800 transition hover:text-blue-900"
              >
                <AppIcon name="bell" size="xs" className="text-blue-700" />
                {fmt(s.unreadNotifications)} unread alert
                {(s.unreadNotifications ?? 0) === 1 ? "" : "s"} in your inbox
              </button>
            )}
          </Panel>
        </div>
      </div>
    </div>
  );
}
