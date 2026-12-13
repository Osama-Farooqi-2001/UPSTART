import React, { useState, useEffect } from "react";
import { Link, useNavigate, useLocation } from "react-router-dom";
import { fetchSignupRoles, registerUser } from "../src/api/authApi";
import AuthPageShell from "../src/components/ui/AuthPageShell";
import BrandMark from "../src/components/ui/BrandMark";
import { useAuthExit } from "../src/hooks/useAuthExit";
import { authLinkState } from "../src/utils/authReturn";
import { EMAIL_ERROR, isValidEmail, resolveOtpExpirySeconds } from "../src/utils/emailValidation";
import { validatePasswordPair } from "../src/utils/passwordPolicy";
import { Eye, EyeOff } from "lucide-react";

const inputClass =
  "w-full px-4 py-3 bg-slate-50 text-gray-900 placeholder-gray-400 text-sm rounded-xl border border-gray-200 focus:outline-none focus:ring-2 focus:ring-blue-600 focus:bg-white transition duration-200";

export default function Signup() {
  const navigate = useNavigate();
  const location = useLocation();
  const exitAuth = useAuthExit();

  const [roles, setRoles] = useState([]);
  const [rolesLoading, setRolesLoading] = useState(true);
  const [rolesError, setRolesError] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);
  const [showPassword, setShowPassword] = useState(false);

  const [formData, setFormData] = useState({
    firstName: "",
    middleName: "",
    lastName: "",
    email: "",
    dob: "",
    role: "",
    password: "",
    confirmPassword: "",
  });

  useEffect(() => {
    let cancelled = false;

    const loadRoles = async () => {
      setRolesLoading(true);
      setRolesError("");

      try {
        const data = await fetchSignupRoles();
        if (!cancelled)
        {
          setRoles(data);
        }
      } catch (err) {
        console.error("Roles fetch error:", err);
        if (!cancelled) {
          setRolesError("Unable to load roles. Make sure the backend is running and refresh the page.");
        }
      } finally {
        if (!cancelled)
        {
          setRolesLoading(false);
        }
      }
    };

    loadRoles();

    return () => {
      cancelled = true;
    };
  }, []);

  const handleChange = (e) => {
    setFormData({ ...formData, [e.target.name]: e.target.value });
    setError("");
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");

    if (!formData.firstName.trim() || !formData.lastName.trim()) {
      setError("First name and last name are required.");
      return;
    }

    if (!isValidEmail(formData.email)) {
      setError(EMAIL_ERROR);
      return;
    }

    if (!formData.role) {
      setError("Please select a role.");
      return;
    }

    const passwordError = validatePasswordPair(formData.password, formData.confirmPassword);
    if (passwordError) {
      setError(passwordError);
      return;
    }

    setLoading(true);

    try {
      const result = await registerUser({
        firstName: formData.firstName.trim(),
        middleName: formData.middleName.trim() || null,
        lastName: formData.lastName.trim(),
        email: formData.email.trim(),
        dateOfBirth: formData.dob,
        role: formData.role,
        password: formData.password,
        confirmPassword: formData.confirmPassword,
      });

      const email = result?.email || formData.email.trim();
      const sessionId = result?.sessionId || "";
      const username = result?.username || "";
      const params = new URLSearchParams({
        email,
        purpose: "signup",
      });
      if (sessionId)
      {
        params.set("sessionId", sessionId);
      }
      if (username) {
        params.set("username", username);
        localStorage.setItem("username", username);
      }
      if (result?.expiresAtUtc) {
        params.set("expiresAtUtc", result.expiresAtUtc);
      } else {
        params.set("expiresInMinutes", String(resolveOtpExpirySeconds(result) / 60));
      }

      navigate(`/verify-otp?${params.toString()}`, {
        replace: true,
        state: authLinkState(location),
      });
    } catch (err) {
      console.error("Signup error:", err);
      setError(err.response?.data?.message || "Unable to complete registration. Please try again.");
    } finally {
      setLoading(false);
    }
  };

  const availableRoles = roles;

  const roleDropdownMessage = rolesLoading
    ? "Loading roles..."
    : rolesError
    ? "Could not load roles"
    : availableRoles.length === 0
    ? "No roles available"
    : "Select a role";

  return (
    <AuthPageShell className="max-w-lg" onClose={exitAuth}>
        <div className="flex justify-center mb-5">
          <BrandMark size="md" />
        </div>
        <div className="text-center mb-8">
          <h2 className="text-2xl sm:text-3xl font-bold text-blue-950 tracking-tight">
            Create your account
          </h2>
          <p className="text-gray-400 text-xs sm:text-sm mt-1">
            Join Upstart in a few simple steps.
          </p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-5">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-500 mb-1.5 pl-1">
                First name
              </label>
              <input
                type="text"
                name="firstName"
                required
                value={formData.firstName}
                onChange={handleChange}
                placeholder="John"
                className={inputClass}
              />
            </div>
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-500 mb-1.5 pl-1">
                Middle name
              </label>
              <input
                type="text"
                name="middleName"
                value={formData.middleName}
                onChange={handleChange}
                placeholder="Optional"
                className={inputClass}
              />
            </div>
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-500 mb-1.5 pl-1">
                Last name
              </label>
              <input
                type="text"
                name="lastName"
                required
                value={formData.lastName}
                onChange={handleChange}
                placeholder="Doe"
                className={inputClass}
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-500 mb-1.5 pl-1">
              Email
            </label>
            <input
              type="email"
              name="email"
              required
              autoComplete="email"
              value={formData.email}
              onChange={handleChange}
              placeholder="you@example.com"
              className={inputClass}
            />
            <p className="mt-1.5 text-xs text-slate-500">
              After signup, sign in with your{" "}
              <span className="font-medium text-slate-700">username</span>{" "}
              (from{" "}
              <span className="font-medium text-slate-700">
                {formData.firstName.trim() && formData.lastName.trim()
                  ? `${formData.firstName.trim().toLowerCase().replace(/[\s\-'.]/g, "")}.${formData.lastName.trim().toLowerCase().replace(/[\s\-'.]/g, "")}`
                  : "firstname.lastname"}
              </span>
              {formData.firstName.trim() && formData.lastName.trim()
                ? "; a number is added if taken"
                : ""}
              ) — not your email.
            </p>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-500 mb-1.5 pl-1">
              Date of birth
            </label>
            <input
              type="date"
              name="dob"
              required
              value={formData.dob}
              onChange={handleChange}
              className={inputClass}
            />
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-500 mb-1.5 pl-1">
              I am joining as
            </label>
            <select
              name="role"
              value={formData.role}
              onChange={handleChange}
              required
              disabled={rolesLoading || availableRoles.length === 0}
              className={inputClass}
            >
              <option value="" disabled>
                {roleDropdownMessage}
              </option>
              {availableRoles.map((role) => (
                <option key={role.name} value={role.name}>
                  {role.name}
                </option>
              ))}
            </select>
            {rolesError && (
              <p className="mt-1.5 text-xs text-red-600">{rolesError}</p>
            )}
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-500 mb-1.5 pl-1">
              Password
            </label>
            <div className="relative">
              <input
                type={showPassword ? "text" : "password"}
                name="password"
                required
                autoComplete="new-password"
                value={formData.password}
                onChange={handleChange}
                placeholder="At least 8 characters"
                className={`${inputClass} pr-16`}
              />
              <button
                type="button"
                onClick={() => setShowPassword((prev) => !prev)}
                className="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 hover:text-blue-600 transition p-1"
                aria-label={showPassword ? "Hide password" : "Show password"}
              >
                {showPassword ? <EyeOff size={18} /> : <Eye size={18} />}
              </button>
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-500 mb-1.5 pl-1">
              Confirm password
            </label>
            <input
              type={showPassword ? "text" : "password"}
              name="confirmPassword"
              required
              autoComplete="new-password"
              value={formData.confirmPassword}
              onChange={handleChange}
              placeholder="Re-enter your password"
              className={inputClass}
            />
          </div>

          {error && (
            <div className="bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded-lg text-sm">
              {error}
            </div>
          )}

          <button
            type="submit"
            disabled={loading}
            className="w-full bg-blue-600 hover:bg-blue-500 disabled:opacity-60 text-white text-sm font-semibold py-3 px-4 rounded-xl transition shadow-md"
          >
            {loading ? "Creating account..." : "Sign up"}
          </button>
        </form>

        <div className="mt-8 text-center border-t border-gray-100 pt-6">
          <p className="text-xs sm:text-sm text-gray-500">
            Already have an account?{" "}
            <Link
              to="/login"
              state={authLinkState(location)}
              className="font-bold text-blue-600 hover:text-blue-500 hover:underline transition"
            >
              Sign in
            </Link>
          </p>
        </div>
    </AuthPageShell>
  );
}
