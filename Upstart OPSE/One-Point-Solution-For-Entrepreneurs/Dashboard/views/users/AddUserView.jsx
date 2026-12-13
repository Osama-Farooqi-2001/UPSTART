import React, { useEffect, useState } from "react";
import { UserPlus } from "lucide-react";
import PageHeader from "../../components/common/PageHeader";
import API from "../../../src/api/api";
import { createAdminUser } from "../../../src/api/adminApi";
import { fetchSignupRoles, getApiErrorMessage } from "../../../src/api/authApi";
import { normalizeRoles } from "../../../src/api/roleUtils";
import { EMAIL_ERROR, isValidEmail } from "../../../src/utils/emailValidation";

const inputClass =
  "w-full px-4 py-2 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500 text-sm";

export default function AddUserView() {
  const [roles, setRoles] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [form, setForm] = useState({
    firstName: "",
    middleName: "",
    lastName: "",
    email: "",
    role: "",
    password: "",
  });

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const response = await API.get("/auth/roles");
        const list = normalizeRoles(response.data);
        if (!cancelled)
        {
          setRoles(list.length > 0 ? list : await fetchSignupRoles());
        }
      } catch {
        try {
          const fallback = await fetchSignupRoles();
          if (!cancelled)
          {
            setRoles(fallback);
          }
        } catch {
          if (!cancelled)
          {
            setRoles([]);
          }
        }
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const handleChange = (e) => {
    setForm((prev) => ({ ...prev, [e.target.name]: e.target.value }));
    setError("");
    setSuccess("");
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    setSuccess("");

    if (!form.firstName.trim() || !form.lastName.trim() || !form.email.trim() || !form.role) {
      setError("First name, last name, email, and role are required.");
      return;
    }

    if (!isValidEmail(form.email)) {
      setError(EMAIL_ERROR);
      return;
    }

    if (form.password && form.password.length < 8) {
      setError("Password must be at least 8 characters, or leave it blank to auto-generate one.");
      return;
    }

    setLoading(true);
    try {
      const result = await createAdminUser({
        firstName: form.firstName.trim(),
        middleName: form.middleName.trim() || null,
        lastName: form.lastName.trim(),
        email: form.email.trim(),
        role: form.role,
        // Never send "" — backend treats missing/null as "auto-generate password".
        ...(form.password.trim()
          ? { password: form.password.trim() }
          : {}),
      });

      setSuccess(
        result?.message ||
          `Account created. Username ${result?.username || ""} was emailed to ${result?.email || form.email}.`
      );
      setForm({
        firstName: "",
        middleName: "",
        lastName: "",
        email: "",
        role: "",
        password: "",
      });
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to create user."));
    } finally {
      setLoading(false);
    }
  };

  return (
    <>
      <PageHeader title="Add New User" icon={<UserPlus size={22} />} />
      <div className="bg-white rounded-xl shadow-md p-8 max-w-2xl">
        <p className="text-sm text-slate-500 mb-6">
          Create an account and we will email the user a welcome message with their username and password.
          Username is auto-generated as <span className="font-medium text-slate-700">firstname.lastname</span>
          {" "}(with 1, 2, … appended if needed). Leave password blank to generate a temporary one.
        </p>

        <form className="space-y-5" onSubmit={handleSubmit}>
          <div className="grid gap-4 sm:grid-cols-3">
            <div>
              <label className="block text-sm font-medium text-slate-900 mb-2">First name</label>
              <input
                name="firstName"
                value={form.firstName}
                onChange={handleChange}
                className={inputClass}
                placeholder="First name"
                required
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-900 mb-2">Middle name</label>
              <input
                name="middleName"
                value={form.middleName}
                onChange={handleChange}
                className={inputClass}
                placeholder="Optional"
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-slate-900 mb-2">Last name</label>
              <input
                name="lastName"
                value={form.lastName}
                onChange={handleChange}
                className={inputClass}
                placeholder="Last name"
                required
              />
            </div>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-900 mb-2">Email</label>
            <input
              type="email"
              name="email"
              value={form.email}
              onChange={handleChange}
              className={inputClass}
              placeholder="user@example.com"
              required
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-900 mb-2">Role</label>
            <select
              name="role"
              value={form.role}
              onChange={handleChange}
              className={inputClass}
              required
            >
              <option value="">Select a role</option>
              {roles.map((role) => (
                <option key={role.id} value={role.name}>
                  {role.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-900 mb-2">
              Password <span className="text-slate-400 font-normal">(optional)</span>
            </label>
            <input
              type="text"
              name="password"
              value={form.password}
              onChange={handleChange}
              className={inputClass}
              placeholder="Leave blank to auto-generate"
              autoComplete="new-password"
            />
          </div>

          {error && (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}
          {success && (
            <div className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">
              {success}
            </div>
          )}

          <button
            type="submit"
            disabled={loading}
            className="w-full px-4 py-2.5 bg-blue-600 text-white rounded-lg hover:bg-blue-500 transition font-medium disabled:opacity-60"
          >
            {loading ? "Creating..." : "Create user & email credentials"}
          </button>
        </form>
      </div>
    </>
  );
}
