import React, { useState, useEffect } from "react";
import PageHeader from "../../components/common/PageHeader";
import { broadcastNotification } from "../../../src/api/notificationsApi";
import { fetchAdminUsers } from "../../../src/api/adminApi";
import { getApiErrorMessage } from "../../../src/api/authApi";

const AUDIENCE_OPTIONS = [
  { value: "all", label: "All users (every role)" },
  { value: "role", label: "Specific role" },
  { value: "users", label: "Specific user" },
];

const ROLE_OPTIONS = [
  { label: "Entrepreneur", value: "entrepreneure" },
  { label: "Vendor", value: "vendor" },
  { label: "Mentor", value: "mentor" },
  { label: "Marketing", value: "markerting" },
  { label: "Courier", value: "courior" },
];

export default function SendNotificationView() {
  const [audience, setAudience] = useState("all");
  const [targetRole, setTargetRole] = useState("vendor");
  const [targetUserId, setTargetUserId] = useState("");
  const [users, setUsers] = useState([]);
  const [title, setTitle] = useState("");
  const [message, setMessage] = useState("");
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    fetchAdminUsers()
      .then(setUsers)
      .catch(() => setUsers([]));
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    setSuccess("");
    setLoading(true);
    try {
      const payload = { title, message };
      if (audience === "role") {
        payload.targetRole = targetRole;
      } else if (audience === "users") {
        if (!targetUserId) {
          setError("Select a user.");
          setLoading(false);
          return;
        }
        payload.targetUserId = targetUserId;
      }
      await broadcastNotification(payload);
      setSuccess("Notification broadcast successfully.");
      setTitle("");
      setMessage("");
      setTargetUserId("");
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to send notification."));
    } finally {
      setLoading(false);
    }
  };

  return (
    <>
      <PageHeader title="Send Notification" icon="🔔" subtitle="Admin broadcast to all users, a role, or one user." />
      <div className="bg-white rounded-xl shadow-md p-8 max-w-2xl">
        <form onSubmit={handleSubmit} className="space-y-6">
          <div>
            <label className="block text-sm font-medium text-slate-900 mb-2">Audience</label>
            <select
              value={audience}
              onChange={(e) => setAudience(e.target.value)}
              className="w-full px-4 py-2 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500"
            >
              {AUDIENCE_OPTIONS.map((opt) => (
                <option key={opt.value} value={opt.value}>{opt.label}</option>
              ))}
            </select>
          </div>

          {audience === "role" && (
            <div>
              <label className="block text-sm font-medium text-slate-900 mb-2">Target role</label>
              <select
                value={targetRole}
                onChange={(e) => setTargetRole(e.target.value)}
                className="w-full px-4 py-2 border border-slate-300 rounded-lg"
              >
                {ROLE_OPTIONS.map((r) => (
                  <option key={r.value} value={r.value}>{r.label}</option>
                ))}
              </select>
            </div>
          )}

          {audience === "users" && (
            <div>
              <label className="block text-sm font-medium text-slate-900 mb-2">Select user</label>
              <select
                value={targetUserId}
                onChange={(e) => setTargetUserId(e.target.value)}
                className="w-full px-4 py-2 border border-slate-300 rounded-lg"
                required
              >
                <option value="">Choose user...</option>
                {users.map((user) => (
                  <option key={user.userId} value={user.userId}>
                    {user.username ?? user.email} ({user.role})
                  </option>
                ))}
              </select>
            </div>
          )}

          <div>
            <label className="block text-sm font-medium text-slate-900 mb-2">Subject</label>
            <input
              type="text"
              required
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              className="w-full px-4 py-2 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500"
              placeholder="Platform update or instruction"
            />
          </div>
          <div>
            <label className="block text-sm font-medium text-slate-900 mb-2">Message</label>
            <textarea
              rows={6}
              required
              value={message}
              onChange={(e) => setMessage(e.target.value)}
              className="w-full px-4 py-2 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500"
              placeholder="Write your message here..."
            />
          </div>

          {error && <p className="text-sm text-red-600">{error}</p>}
          {success && <p className="text-sm text-green-600">{success}</p>}

          <button
            type="submit"
            disabled={loading}
            className="w-full px-4 py-2 bg-blue-500 text-white rounded-lg hover:bg-blue-600 transition font-medium disabled:bg-slate-400"
          >
            {loading ? "Sending..." : "Send Notification"}
          </button>
        </form>
      </div>
    </>
  );
}
