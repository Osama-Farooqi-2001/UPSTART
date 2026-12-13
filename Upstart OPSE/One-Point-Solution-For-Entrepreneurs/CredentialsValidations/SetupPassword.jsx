import React, { useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { getApiErrorMessage, setupPassword } from "../src/api/authApi";
import { validatePasswordPair } from "../src/utils/passwordPolicy";
import AuthPageShell from "../src/components/ui/AuthPageShell";
import { useAuthExit } from "../src/hooks/useAuthExit";
import { authLinkState } from "../src/utils/authReturn";
import { getDashboardByRole, resolvePostAuthDestination } from "../src/utils/dashboardUtils";
import { KeyRound } from "lucide-react";

const inputClass =
  "w-full px-4 py-3 bg-slate-50 text-gray-900 placeholder-gray-400 text-sm rounded-xl border border-gray-200 focus:outline-none focus:ring-2 focus:ring-blue-600 focus:border-blue-600 focus:bg-white transition duration-200";

export default function SetupPassword() {
  const location = useLocation();
  const exitAuth = useAuthExit();

  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  const token = localStorage.getItem("token");

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");

    const passwordError = validatePasswordPair(password, confirmPassword);
    if (passwordError) {
      setError(passwordError);
      return;
    }

    if (!token) {
      setError("Please sign in with your temporary password first.");
      return;
    }

    setLoading(true);

    try {
      // First-login must use setup-password only (JWT already proved the temp login).
      // Never call change-password here — it re-checks the temp password and fails
      // after that credential row is consumed.
      const data = await setupPassword({
        newPassword: password,
        confirmPassword,
      });

      sessionStorage.removeItem("pendingCurrentPassword");

      // Persist the fresh post-setup session immediately, then go straight into the app.
      if (data?.token) {
        localStorage.setItem("token", data.token);
      }
      if (data?.username) {
        localStorage.setItem("username", data.username);
      }
      if (data?.userId) {
        localStorage.setItem("userId", data.userId);
      }
      if (data?.role) {
        localStorage.setItem("role", String(data.role).replace(/"/g, "").trim());
      }
      if (typeof data?.isSuperAdmin === "boolean") {
        localStorage.setItem("isSuperAdmin", String(data.isSuperAdmin));
      }
      localStorage.setItem("requiresPasswordChange", "false");
      localStorage.removeItem("passwordSetupStatus");

      const needsProfile =
        data?.requiresProfileCompletion === true ||
        data?.profileCompletionRequired === true;
      localStorage.setItem("requiresProfileCompletion", String(needsProfile));

      const role = data?.role || localStorage.getItem("role") || "User";
      const isSuperAdmin =
        typeof data?.isSuperAdmin === "boolean"
          ? data.isSuperAdmin
          : localStorage.getItem("isSuperAdmin") === "true";

      let dash =
        data?.dashboardRoute ||
        localStorage.getItem("dashboardRoute") ||
        getDashboardByRole(role, isSuperAdmin);

      // Never bounce a successful setup back to the login screen.
      if (!dash || dash === "/login" || dash === "/setup-password") {
        dash = needsProfile
          ? "/profile/complete"
          : getDashboardByRole(role, isSuperAdmin);
        if (!dash || dash === "/login") {
          dash = "/profile/complete";
        }
      }

      const { destination } = resolvePostAuthDestination({
        role,
        isSuperAdmin,
        requiresProfileCompletion: needsProfile,
        dashboardRoute: dash === "/profile/complete" ? getDashboardByRole(role, isSuperAdmin) : dash,
      });

      const next =
        !destination || destination === "/login" || destination === "/setup-password"
          ? needsProfile
            ? "/profile/complete"
            : dash
          : destination;

      localStorage.setItem("dashboardRoute", next === "/profile/complete" ? getDashboardByRole(role, isSuperAdmin) : next);
      localStorage.setItem("redirectTo", next);

      // Full navigation so ProtectedRoute / dashboard auth always see the new token.
      window.location.assign(next);
    } catch (err) {
      console.error("Setup password error:", err?.response?.data ?? err);
      const status = err?.response?.status;
      if (status === 401) {
        setError("Your session expired. Sign in with your temporary password, then set a new one.");
      } else {
        setError(
          getApiErrorMessage(
            err,
            "Unable to set your password. Please try again."
          )
        );
      }
    } finally {
      setLoading(false);
    }
  };

  if (!token) {
    return (
      <AuthPageShell onClose={exitAuth}>
        <div className="text-center py-4">
          <h1 className="text-xl font-bold text-blue-950 tracking-tight">
            Sign in required
          </h1>
          <p className="text-gray-500 text-sm mt-2 leading-relaxed max-w-sm mx-auto">
            Sign in with the temporary password from your email, then choose a permanent password.
          </p>
          <Link
            to="/login"
            state={authLinkState(location)}
            className="inline-block mt-6 text-sm font-semibold text-blue-600 hover:text-blue-500 hover:underline transition"
          >
            Back to sign in
          </Link>
        </div>
      </AuthPageShell>
    );
  }

  return (
    <AuthPageShell onClose={exitAuth}>
      <div className="flex justify-center mb-6">
        <div className="w-12 h-12 rounded-2xl bg-blue-600 text-white flex items-center justify-center shadow-lg shadow-blue-600/20">
          <KeyRound size={20} strokeWidth={2} aria-hidden="true" />
        </div>
      </div>

      <div className="text-center mb-8">
        <h1 className="text-2xl sm:text-3xl font-bold text-blue-950 tracking-tight">
          Set your password
        </h1>
        <p className="text-gray-500 text-sm mt-2 max-w-sm mx-auto leading-relaxed">
          Your temporary password was already verified at sign-in. Enter and confirm a new permanent password only — no current password needed.
        </p>
      </div>

      <form onSubmit={handleSubmit} className="space-y-5" autoComplete="off">
        {/* Hidden username field helps browsers not treat this as a "current password" change form. */}
        <input
          type="text"
          name="username"
          autoComplete="username"
          defaultValue={typeof window !== "undefined" ? localStorage.getItem("username") || "" : ""}
          readOnly
          className="sr-only"
          tabIndex={-1}
          aria-hidden="true"
        />
        <div>
          <label
            htmlFor="password"
            className="block text-xs font-semibold uppercase tracking-wider text-slate-500 mb-1.5"
          >
            New password
          </label>
          <div className="relative">
            <input
              id="password"
              type={showPassword ? "text" : "password"}
              required
              autoComplete="new-password"
              value={password}
              onChange={(e) => {
                setPassword(e.target.value);
                setError("");
              }}
              placeholder="At least 8 characters"
              className={`${inputClass} pr-16`}
            />
            <button
              type="button"
              onClick={() => setShowPassword((prev) => !prev)}
              className="absolute right-4 top-1/2 -translate-y-1/2 text-gray-400 hover:text-blue-600 transition text-xs font-semibold"
            >
              {showPassword ? "Hide" : "Show"}
            </button>
          </div>
        </div>

        <div>
          <label
            htmlFor="confirmPassword"
            className="block text-xs font-semibold uppercase tracking-wider text-slate-500 mb-1.5"
          >
            Confirm password
          </label>
          <input
            id="confirmPassword"
            type={showPassword ? "text" : "password"}
            required
            autoComplete="new-password"
            value={confirmPassword}
            onChange={(e) => {
              setConfirmPassword(e.target.value);
              setError("");
            }}
            placeholder="Re-enter your password"
            className={inputClass}
          />
        </div>

        {error && (
          <div className="flex gap-3 bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded-xl text-sm">
            <span className="shrink-0">!</span>
            <p>{error}</p>
          </div>
        )}

        <button
          type="submit"
          disabled={loading}
          className="w-full bg-blue-600 hover:bg-blue-500 disabled:opacity-60 disabled:cursor-not-allowed text-white text-sm font-semibold py-3 px-4 rounded-xl transition shadow-md inline-flex items-center justify-center gap-2"
        >
          {loading ? (
            <>
              <span className="h-4 w-4 animate-spin rounded-full border-2 border-white/40 border-t-white" />
              Saving...
            </>
          ) : (
            "Save password & continue"
          )}
        </button>
      </form>

      <div className="mt-8 text-center border-t border-gray-100 pt-6">
        <Link
          to="/login"
          state={authLinkState(location)}
          className="text-sm font-semibold text-blue-600 hover:text-blue-500 transition inline-flex items-center gap-1.5"
        >
          <span>←</span>
          Back to sign in
        </Link>
      </div>
    </AuthPageShell>
  );
}
