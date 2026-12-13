import React from "react";
import PageHeader from "../../components/common/PageHeader";
import { useProfile } from "../../hooks/useProfile";
import { normalizeRole, isServiceProvider } from "../../constants/roles";
import UserAvatar from "../../../src/components/ui/UserAvatar";
import VerifiedBadge from "../../../src/components/ui/VerifiedBadge";
import { formatUserId } from "../../../src/utils/profileUtils";

export default function ProfileView({ username, role }) {
  const { profile, loading, error } = useProfile();
  const normalizedRole = normalizeRole(role);
  const isProvider = isServiceProvider(role);

  const display = profile ?? {};
  const fullName =
    [display.firstName, display.lastName].filter(Boolean).join(" ").trim() ||
    display.displayName ||
    display.username ||
    username;
  const verificationStatus =
    display.verificationStatus ?? (display.isVerified ? "Verified" : "Pending");

  return (
    <>
      <PageHeader
        title={isProvider ? "My Gig Profile" : "My Profile"}
        icon="👤"
        subtitle={isProvider ? "Your public-facing professional profile." : "Your account overview."}
      />
      {loading ? (
        <div className="text-slate-500 py-10">Loading profile...</div>
      ) : (
        <div className="bg-white rounded-2xl shadow-md overflow-hidden max-w-3xl">
          <div className="h-28 bg-gradient-to-r from-blue-600 to-indigo-600" />
          <div className="px-8 pb-8 -mt-10">
            <UserAvatar user={display} name={fullName} role={normalizedRole} size="xl" />
            <div className="flex flex-wrap items-center gap-2 mt-4">
              <h2 className="text-2xl font-bold text-slate-900">{fullName}</h2>
              <VerifiedBadge user={display} showLabel />
            </div>
            <p className="text-sm uppercase tracking-wide text-slate-500">{normalizedRole}</p>
            {display.headline && <p className="mt-2 text-slate-700">{display.headline}</p>}

            <div className="mt-6 grid gap-4 sm:grid-cols-2">
              <Info label="User ID" value={formatUserId(display.userId)} />
              <Info label="Email" value={display.email ?? "—"} />
              <Info label="Phone" value={display.phone ?? "—"} />
              <Info label="Domain / Category" value={display.domain ?? display.category ?? "—"} />
              <Info label="Verification" value={verificationStatus} />
              {isProvider && (
                <Info label="Rating" value={display.rating ?? display.averageRating ?? "New"} />
              )}
            </div>

            {display.bio && (
              <div className="mt-6">
                <h3 className="font-semibold text-slate-900 mb-2">About</h3>
                <p className="text-slate-600 leading-relaxed">{display.bio}</p>
              </div>
            )}

            {error && <p className="mt-4 text-sm text-red-600">{error}</p>}
          </div>
        </div>
      )}
    </>
  );
}

function Info({ label, value }) {
  return (
    <div className="rounded-xl border border-slate-200 p-4">
      <p className="text-xs uppercase tracking-wide text-slate-500">{label}</p>
      <p className="font-medium text-slate-900 mt-1 break-all">{value}</p>
    </div>
  );
}
