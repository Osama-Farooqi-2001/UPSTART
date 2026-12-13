import React, { useState } from "react";
import { Link, useLocation, useSearchParams } from "react-router-dom";
import { getApiErrorMessage, resetPassword } from "../src/api/authApi";
import { validatePasswordPair } from "../src/utils/passwordPolicy";
import AuthPageShell from "../src/components/ui/AuthPageShell";
import { useAuthExit } from "../src/hooks/useAuthExit";
import { authLinkState } from "../src/utils/authReturn";
import { Check, KeyRound } from "lucide-react";

const inputClass =
  "w-full px-4 py-3 bg-slate-50 text-gray-900 placeholder-gray-400 text-sm rounded-xl border border-gray-200 focus:outline-none focus:ring-2 focus:ring-blue-600 focus:border-blue-600 focus:bg-white transition duration-200";

export default function ResetPassword() {
  const location = useLocation();
  const exitAuth = useAuthExit();
  const [searchParams] = useSearchParams();

  const email = searchParams.get("email") ?? "";
  const sessionId = searchParams.get("sessionId") ?? "";

  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [isSuccess, setIsSuccess] = useState(false);

  const hasValidLink = Boolean(email && sessionId);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");

    const passwordError = validatePasswordPair(password, confirmPassword);
    if (passwordError) {
      setError(passwordError);
      return;
    }

    setLoading(true);

    try {
      await resetPassword({
        email,
        sessionId,
        newPassword: password,
        confirmPassword,
      });
      setIsSuccess(true);
    } catch (err) {
      console.error("Reset password error:", err?.response?.data ?? err);
      setError(
        getApiErrorMessage(
          err,
          "Unable to reset password. Please verify your email code again."
        )
      );
    } finally {
      setLoading(false);
    }
  };

  return (
    <AuthPageShell onClose={exitAuth}>
      {!hasValidLink ? (
        <div className="text-center py-4">
          <h1 className="text-xl font-bold text-blue-950 tracking-tight">
            Verification required
          </h1>
          <p className="text-gray-500 text-sm mt-2 leading-relaxed max-w-sm mx-auto">
            Start from forgot password and enter the email code first.
          </p>
          <Link
            to="/forgot-password"
            state={authLinkState(location)}
            className="inline-block mt-6 text-sm font-semibold text-blue-600 hover:text-blue-500 hover:underline transition"
          >
            Forgot password
          </Link>
        </div>
      ) : isSuccess ? (
        <div className="text-center py-4">
          <div className="w-14 h-14 bg-emerald-50 text-emerald-600 rounded-full flex items-center justify-center mx-auto mb-5 border border-emerald-200">
            <Check size={24} strokeWidth={2.5} aria-hidden="true" />
          </div>
          <h1 className="text-xl font-bold text-blue-950 tracking-tight">
            Password updated
          </h1>
          <p className="text-gray-500 text-sm mt-2 leading-relaxed max-w-sm mx-auto">
            You can now sign in with your new password.
          </p>
          <Link
            to="/login"
            state={authLinkState(location)}
            className="inline-block mt-6 w-full bg-blue-600 hover:bg-blue-500 text-white text-sm font-semibold py-3 px-4 rounded-xl transition shadow-md"
          >
            Continue to sign in
          </Link>
        </div>
      ) : (
        <>
          <div className="flex justify-center mb-6">
            <div className="w-12 h-12 rounded-2xl bg-blue-600 text-white flex items-center justify-center shadow-lg shadow-blue-600/20">
              <KeyRound size={20} strokeWidth={2} aria-hidden="true" />
            </div>
          </div>

          <div className="text-center mb-8">
            <h1 className="text-2xl sm:text-3xl font-bold text-blue-950 tracking-tight">
              Set a new password
            </h1>
            <p className="text-gray-500 text-sm mt-2">
              Choose a new password for{" "}
              <span className="font-medium text-gray-700 break-all">{email}</span>
            </p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-5">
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
                  Updating...
                </>
              ) : (
                "Update password"
              )}
            </button>
          </form>
        </>
      )}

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
