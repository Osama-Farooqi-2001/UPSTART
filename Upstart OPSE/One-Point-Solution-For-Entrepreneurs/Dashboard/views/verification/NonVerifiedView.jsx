import React, { useState, useEffect } from "react";
import PageHeader from "../../components/common/PageHeader";
import { fetchNonVerifiedUsers } from "../../../src/api/verificationApi";

export default function NonVerifiedView() {
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchNonVerifiedUsers()
      .then(setUsers)
      .catch(() => setUsers([]))
      .finally(() => setLoading(false));
  }, []);

  return (
    <>
      <PageHeader title="Non-Verified Users" icon="🏬" />
      <div className="bg-white rounded-xl shadow-md overflow-hidden">
        {loading ? (
          <div className="p-8 text-center text-slate-500">Loading...</div>
        ) : (
          <table className="w-full">
            <thead className="bg-slate-100 border-b">
              <tr>
                <th className="px-6 py-4 text-left text-sm font-semibold">User</th>
                <th className="px-6 py-4 text-left text-sm font-semibold">Role</th>
                <th className="px-6 py-4 text-left text-sm font-semibold">Profile</th>
              </tr>
            </thead>
            <tbody>
              {users.map((user) => (
                <tr key={user.userId ?? user.id} className="border-b hover:bg-slate-50">
                  <td className="px-6 py-4 text-sm">{user.username ?? user.email}</td>
                  <td className="px-6 py-4 text-sm capitalize">{user.role}</td>
                  <td className="px-6 py-4 text-sm">
                    {user.isProfileComplete ? "Complete" : "Incomplete"}
                    {user.verificationStatus ? ` · ${user.verificationStatus}` : ""}
                  </td>
                </tr>
              ))}
              {users.length === 0 && (
                <tr>
                  <td colSpan={3} className="px-6 py-8 text-center text-slate-500">
                    All users are verified or have complete profiles.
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
