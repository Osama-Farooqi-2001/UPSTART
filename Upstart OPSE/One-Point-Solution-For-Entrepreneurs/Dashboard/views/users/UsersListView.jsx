import React, { useState, useEffect } from "react";
import PageHeader from "../../components/common/PageHeader";
import SmartSearchInput from "../../components/search/SmartSearchInput";
import { fetchAdminUsers } from "../../../src/api/adminApi";
import UserAvatar from "../../../src/components/ui/UserAvatar";
import VerifiedBadge from "../../../src/components/ui/VerifiedBadge";

const STATUS_OPTIONS = [
  { value: "all", label: "All statuses" },
  { value: "Verified", label: "Verified" },
  { value: "Rejected", label: "Rejected" },
  { value: "Unverified", label: "Unverified" },
  { value: "Pending", label: "Pending review" },
];

export default function UsersListView({ viewParams = {}, navigateToView }) {
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [roleFilter, setRoleFilter] = useState(viewParams.role || "all");
  const [statusFilter, setStatusFilter] = useState(viewParams.verificationStatus || "all");
  const [search, setSearch] = useState(viewParams.search || "");

  useEffect(() => {
    if (viewParams.role)
    {
      setRoleFilter(viewParams.role);
    }
    if (viewParams.verificationStatus)
    {
      setStatusFilter(viewParams.verificationStatus);
    }
    if (viewParams.search != null)
    {
      setSearch(viewParams.search);
    }
  }, [viewParams.role, viewParams.verificationStatus, viewParams.search]);

  useEffect(() => {
    setLoading(true);
    const params = {
      page: 1,
      pageSize: 200,
    };
    if (roleFilter && roleFilter !== "all")
    {
      params.role = roleFilter;
    }
    if (statusFilter && statusFilter !== "all")
    {
      params.verificationStatus = statusFilter;
    }
    if (search.trim())
    {
      params.search = search.trim();
    }

    fetchAdminUsers(params)
      .then(setUsers)
      .catch(() => setUsers([]))
      .finally(() => setLoading(false));
  }, [roleFilter, statusFilter, search]);

  const roles = [
    "all",
    "Entrepreneur",
    "Mentor",
    "Vendor",
    "Marketing",
    "Courier",
    "Admin",
  ];

  const openProfile = (userId) => {
    navigateToView?.("users-profile", { userId });
  };

  return (
    <>
      <PageHeader title="All Users" icon="👥" />
      <div className="mb-4 flex flex-wrap gap-3">
        <SmartSearchInput
          value={search}
          onChange={setSearch}
          placeholder="Search name, email, city, category, domain…"
          types="user"
          className="min-w-[220px]"
          showSuggestions={false}
        />
        <select
          value={roleFilter}
          onChange={(e) => setRoleFilter(e.target.value)}
          className="rounded-xl border border-slate-300 px-4 py-2"
        >
          {roles.map((role) => (
            <option key={role} value={role}>
              {role === "all" ? "All roles" : role}
            </option>
          ))}
        </select>
        <select
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value)}
          className="rounded-xl border border-slate-300 px-4 py-2"
        >
          {STATUS_OPTIONS.map((opt) => (
            <option key={opt.value} value={opt.value}>
              {opt.label}
            </option>
          ))}
        </select>
      </div>
      <div className="overflow-hidden rounded-xl bg-white shadow-md">
        {loading ? (
          <div className="p-8 text-center text-slate-500">Loading users...</div>
        ) : (
          <table className="w-full">
            <thead className="border-b border-slate-200 bg-slate-100">
              <tr>
                <th className="px-6 py-4 text-left text-sm font-semibold text-slate-900">Name</th>
                <th className="px-6 py-4 text-left text-sm font-semibold text-slate-900">Email</th>
                <th className="px-6 py-4 text-left text-sm font-semibold text-slate-900">Role</th>
                <th className="px-6 py-4 text-left text-sm font-semibold text-slate-900">Status</th>
                <th className="px-6 py-4 text-left text-sm font-semibold text-slate-900">Actions</th>
              </tr>
            </thead>
            <tbody>
              {users.map((user) => {
                const id = user.userId ?? user.id;
                const status = user.verificationStatus ?? (user.isVerified ? "Verified" : "Unverified");
                return (
                  <tr key={id} className="border-b border-slate-200 hover:bg-slate-50">
                    <td className="px-6 py-4 text-sm text-slate-900">
                      <div className="flex items-center gap-3">
                        <UserAvatar user={user} size="sm" showVerifiedBadge={false} />
                        <span className="flex items-center gap-1.5">
                          {user.username ?? user.displayName ?? "—"}
                          <VerifiedBadge user={user} size="sm" />
                        </span>
                      </div>
                    </td>
                    <td className="px-6 py-4 text-sm text-slate-600">{user.email ?? "—"}</td>
                    <td className="px-6 py-4 text-sm capitalize text-slate-900">{user.role ?? "—"}</td>
                    <td className="px-6 py-4 text-sm">
                      <span
                        className={`rounded-full px-3 py-1 text-xs font-medium ${
                          status === "Verified"
                            ? "bg-green-100 text-green-700"
                            : status === "Rejected"
                              ? "bg-red-100 text-red-700"
                              : "bg-amber-100 text-amber-700"
                        }`}
                      >
                        {status}
                      </span>
                    </td>
                    <td className="px-6 py-4 text-sm">
                      <button
                        type="button"
                        onClick={() => openProfile(id)}
                        className="rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-blue-500"
                      >
                        View Profile
                      </button>
                    </td>
                  </tr>
                );
              })}
              {users.length === 0 && (
                <tr>
                  <td colSpan={5} className="px-6 py-8 text-center text-slate-500">
                    No users found.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        )}
      </div>
    </>
  );
}
