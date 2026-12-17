import React, { useState } from "react";
import { Link, useNavigate, useLocation } from "react-router-dom";
import { getApiErrorMessage, requestPasswordReset } from "../src/api/authApi";
import AuthPageShell from "../src/components/ui/AuthPageShell";
import { useAuthExit } from "../src/hooks/useAuthExit";
import { authLinkState } from "../src/utils/authReturn";
import {
  EMAIL_ERROR,
  isValidEmail,
  resolveOtpExpirySeconds,
} from "../src/utils/emailValidation";
import { ArrowLeft, LockKeyhole } from "lucide-react";

const inputClass =
  "w-full px-4 py-3 bg-slate-50 text-gray-900 placeholder-gray-400 text-sm rounded-xl border border-gray-200 focus:outline-none focus:ring-2 focus:ring-blue-600 focus:border-blue-600 focus:bg-white transition duration-200";

function SendingSpinner({ email }) {
  return (
    <div className="text-center py-8" role="status" aria-live="polite">
      <div className="mx-auto mb-6 h-10 w-10 animate-spin rounded-full border-4 border-blue-200 border-t-blue-600" />
      <h1 className="text-xl font-bold text-blue-950 tracking-tight">
        Sending verification code
      </h1>
      <p className="text-gray-500 text-sm mt-2 max-w-xs mx-auto leading-relaxed">
        {email
          ? <>Generating a code for <span className="font-medium text-gray-700 break-all">{email}</span>…</>
          : "Please wait while we generate and email your code…"}
      </p>
    </div>
  );
}

export default function ForgotPassword() {
  const navigate = useNavigate();
  const location = useLocation();
  const exitAuth = useAuthExit();
  const [email, setEmail] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");

    const trimmed = email.trim();
    if (!isValidEmail(trimmed)) {
      setError(EMAIL_ERROR);
      return;
    }

    setLoading(true);

    try {
      const result = await requestPasswordReset(trimmed);

      // Backend returns 503 when otpSent is false; also guard soft failures.
      if (result && result.otpSent === false) {
        setError(
          result.message ||
            "Could not send a verification code. Email may be unavailable on the server."
        );
        return;
      }

      const params = new URLSearchParams({
        email: result?.email || trimmed,
        purpose: "reset-password",
      });
      if (result?.sessionId) {
        params.set("sessionId", result.sessionId);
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
      console.error("Password reset error:", err);
      const timedOut =
        err?.code === "ECONNABORTED" ||
        /timeout/i.test(String(err?.message || ""));
      setError(
        timedOut
          ? "Request timed out while contacting the server. Please try again."
          : getApiErrorMessage(
              err,
              "Could not send a verification code. Check your email and try again."
            )
      );
    } finally {
      setLoading(false);
    }
  };

  return (
    <AuthPageShell onClose={loading ? undefined : exitAuth}>
      {loading ? (
        <SendingSpinner email={email.trim()} />
      ) : (
        <>
          <div className="flex justify-center mb-6">
            <div className="w-12 h-12 rounded-2xl bg-blue-600 text-white flex items-center justify-center shadow-lg shadow-blue-600/20">
              <LockKeyhole size={20} strokeWidth={2} aria-hidden="true" />
            </div>
          </div>

          <div className="text-center mb-8">
            <h1 className="text-2xl sm:text-3xl font-bold text-blue-950 tracking-tight">
              Reset your password
            </h1>
            <p className="text-gray-500 text-sm mt-2 max-w-xs mx-auto leading-relaxed">
              Enter your email and we&apos;ll send a 6-digit verification code.
            </p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-5">
            <div>
              <label
                htmlFor="email"
                className="block text-xs font-semibold uppercase tracking-wider text-slate-500 mb-1.5"
              >
                Email address
              </label>
              <input
                id="email"
                type="email"
                required
                autoComplete="email"
                value={email}
                onChange={(e) => {
                  setEmail(e.target.value);
                  setError("");
                }}
                placeholder="you@example.com"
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
              className="w-full bg-blue-600 hover:bg-blue-500 text-white text-sm font-semibold py-3 px-4 rounded-xl transition shadow-md"
            >
              Send verification code
            </button>
          </form>

          <div className="mt-8 text-center border-t border-gray-100 pt-6">
            <Link
              to="/login"
              state={authLinkState(location)}
              className="text-sm font-semibold text-blue-600 hover:text-blue-500 transition inline-flex items-center gap-1.5"
            >
              <ArrowLeft size={16} aria-hidden="true" />
              Back to sign in
            </Link>
          </div>
        </>
      )}
    </AuthPageShell>
  );
}
