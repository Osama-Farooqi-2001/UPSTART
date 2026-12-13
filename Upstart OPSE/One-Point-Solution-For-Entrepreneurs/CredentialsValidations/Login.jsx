import React, { useState } from "react";
import { Link, useNavigate, useLocation } from "react-router-dom";
import { loginUser, getApiErrorMessage } from "../src/api/authApi";
import AuthPageShell from "../src/components/ui/AuthPageShell";
import BrandMark from "../src/components/ui/BrandMark";
import { useAuthExit } from "../src/hooks/useAuthExit";
import { authLinkState } from "../src/utils/authReturn";
import { resolvePostAuthDestination } from "../src/utils/dashboardUtils";
import { Eye, EyeOff } from "lucide-react";

const inputClass =
  "w-full px-4 py-3 bg-slate-50 text-gray-900 placeholder-gray-400 text-sm rounded-xl border border-gray-200 focus:outline-none focus:ring-2 focus:ring-blue-600 focus:border-blue-600 focus:bg-white transition duration-200";

export default function Login() {
  const navigate = useNavigate();
  const location = useLocation();
  const exitAuth = useAuthExit();

  const [formData, setFormData] = useState({
    username: "",
    password: "",
  });

  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState("");
  const [info, setInfo] = useState(() => location.state?.message || "");
  const [loading, setLoading] = useState(false);

  const handleChange = (e) => {
    setFormData({ ...formData, [e.target.name]: e.target.value });
    setError("");
    setInfo("");
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    setError("");

    try {
      const data = await loginUser({
        username: formData.username.trim(),
        password: formData.password,
      });

      const rawRole = data.role ?? "User";
      const role = String(rawRole).replace(/"/g, "").trim() || "User";
      const username = data.username ?? formData.username;
      const isSuperAdmin = Boolean(data.isSuperAdmin);

      const { destination, requiresProfileCompletion, dashboardRoute } =
        resolvePostAuthDestination({
          role,
          isSuperAdmin,
          requiresProfileCompletion: data.requiresProfileCompletion,
          dashboardRoute: data.dashboardRoute,
          redirectTo: data.redirectTo,
        });

      localStorage.clear();
      localStorage.setItem("token", data.token);
      localStorage.setItem("role", role);
      localStorage.setItem("username", username);
      localStorage.setItem("userId", data.userId ?? data.id ?? "");
      localStorage.setItem("isSuperAdmin", String(isSuperAdmin));
      localStorage.setItem("dashboardRoute", dashboardRoute);
      localStorage.setItem(
        "requiresPasswordChange",
        String(Boolean(data.requiresPasswordChange))
      );
      localStorage.setItem(
        "requiresProfileCompletion",
        String(requiresProfileCompletion)
      );
      if (Array.isArray(data.missingProfileFields)) {
        localStorage.setItem(
          "missingProfileFields",
          JSON.stringify(data.missingProfileFields)
        );
      }

      // Temp-password login already verified here. Setup page only asks for new + confirm.
      if (data.requiresPasswordChange) {
        sessionStorage.removeItem("pendingCurrentPassword");
        navigate("/setup-password", { replace: true });
        return;
      }

      navigate(destination, { replace: true });
    } catch (err) {
      const apiMessage = getApiErrorMessage(
        err,
        "Invalid email, user ID, or password. Please try again."
      );
      const details = err?.response?.data?.details;
      setError(
        details && apiMessage === "Login failed."
          ? `${apiMessage} ${details}`
          : apiMessage
      );
      console.error("Login failed:", err);
    } finally {
      setLoading(false);
    }
  };

  return (
    <AuthPageShell onClose={exitAuth}>
        <div className="flex justify-center mb-6">
          <BrandMark size="md" />
        </div>

        <div className="text-center mb-8">
          <h1 className="text-2xl sm:text-3xl font-bold text-blue-950 tracking-tight">
            Welcome back
          </h1>
          <p className="text-gray-500 text-sm mt-2">
            Sign in to continue to Upstart
          </p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-5">
          <div>
            <label htmlFor="username" className="block text-xs font-semibold uppercase tracking-wider text-slate-500 mb-1.5">
              Username
            </label>
            <input
              id="username"
              type="text"
              name="username"
              required
              autoComplete="username"
              value={formData.username}
              onChange={handleChange}
              placeholder="firstname.lastname"
              className={inputClass}
            />
          </div>

          <div>
            <div className="flex items-center justify-between mb-1.5">
              <label htmlFor="password" className="block text-xs font-semibold uppercase tracking-wider text-slate-500">
                Password
              </label>
              <Link
                to="/forgot-password"
                state={authLinkState(location)}
                className="text-xs font-medium text-blue-600 hover:text-blue-500 hover:underline transition"
              >
                Forgot password?
              </Link>
            </div>
            <div className="relative">
              <input
                id="password"
                type={showPassword ? "text" : "password"}
                name="password"
                required
                autoComplete="current-password"
                value={formData.password}
                onChange={handleChange}
                placeholder="Password"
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

          {info && !error && (
            <div className="flex gap-3 bg-emerald-50 border border-emerald-200 text-emerald-800 px-4 py-3 rounded-xl text-sm">
              <p>{info}</p>
            </div>
          )}

          {error && (
            <div className="flex gap-3 bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded-xl text-sm">
              <span className="shrink-0">!</span>
              <p>{error}</p>
            </div>
          )}

          <button
            type="submit"
            disabled={loading}
            className="w-full bg-blue-600 hover:bg-blue-500 disabled:opacity-60 disabled:cursor-not-allowed text-white text-sm font-semibold py-3 px-4 rounded-xl transition shadow-md"
          >
            {loading ? "Signing in..." : "Sign in"}
          </button>
        </form>

        <div className="mt-8 text-center border-t border-gray-100 pt-6">
          <p className="text-sm text-gray-500">
            Don&apos;t have an account?{" "}
            <Link
              to="/signup"
              state={authLinkState(location)}
              className="font-semibold text-blue-600 hover:text-blue-500 hover:underline transition"
            >
              Create one
            </Link>
          </p>
        </div>
    </AuthPageShell>
  );
}
