import React, { useState, useRef, useEffect } from "react";
import { Link, useNavigate, useSearchParams, useLocation } from "react-router-dom";
import { getApiErrorMessage, resendOtp, verifyOtp } from "../src/api/authApi";
import AuthPageShell from "../src/components/ui/AuthPageShell";
import { useAuthExit } from "../src/hooks/useAuthExit";
import { authLinkState } from "../src/utils/authReturn";
import { getDashboardByRole, resolvePostAuthDestination } from "../src/utils/dashboardUtils";
import {
  OTP_EXPIRY_SECONDS,
  formatMmSs,
  resolveOtpExpirySeconds,
  secondsUntilUtc,
} from "../src/utils/emailValidation";
import { Check, Shield } from "lucide-react";

const OTP_LENGTH = 6;
const RESEND_SECONDS = 60;

function initialExpirySeconds(searchParams) {
  const fromUtc = secondsUntilUtc(searchParams.get("expiresAtUtc"));
  if (fromUtc != null)
  {
    return fromUtc;
  }
  const minutes = Number(searchParams.get("expiresInMinutes"));
  if (Number.isFinite(minutes) && minutes > 0)
  {
    return Math.round(minutes * 60);
  }
  return OTP_EXPIRY_SECONDS;
}

function persistAuthSession(data) {
  const rawRole = data?.role ?? "User";
  const role = String(rawRole).replace(/"/g, "").trim() || "User";
  const username = data?.username ?? "";
  const isSuperAdmin = Boolean(data?.isSuperAdmin);

  const { destination, requiresProfileCompletion, dashboardRoute } =
    resolvePostAuthDestination({
      role,
      isSuperAdmin,
      requiresProfileCompletion: data?.requiresProfileCompletion,
      dashboardRoute: data?.dashboardRoute ?? getDashboardByRole(role, isSuperAdmin),
      redirectTo: data?.redirectTo,
    });

  localStorage.clear();
  localStorage.setItem("token", data.token);
  localStorage.setItem("role", role);
  localStorage.setItem("username", username);
  localStorage.setItem("userId", data?.userId ?? "");
  localStorage.setItem("isSuperAdmin", String(isSuperAdmin));
  localStorage.setItem("dashboardRoute", dashboardRoute);
  localStorage.setItem("requiresProfileCompletion", String(requiresProfileCompletion));

  return { destination };
}

export default function OtpVerification() {
  const navigate = useNavigate();
  const location = useLocation();
  const exitAuth = useAuthExit();
  const [searchParams] = useSearchParams();
  const email = searchParams.get("email") ?? "";
  const usernameFromSignup = searchParams.get("username") ?? "";
  const [sessionId, setSessionId] = useState(searchParams.get("sessionId") ?? "");
  const purpose = searchParams.get("purpose") ?? "signup";
  const isResetFlow = purpose === "reset-password";

  const [otp, setOtp] = useState(Array(OTP_LENGTH).fill(""));
  const [loading, setLoading] = useState(false);
  const [resending, setResending] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState(false);
  const [countdown, setCountdown] = useState(RESEND_SECONDS);
  const [expirySeconds, setExpirySeconds] = useState(() => initialExpirySeconds(searchParams));

  const inputRefs = useRef([]);
  const otpExpired = expirySeconds <= 0;

  useEffect(() => {
    inputRefs.current[0]?.focus();
  }, []);

  useEffect(() => {
    if (countdown <= 0)
    {
      return;
    }
    const timer = setTimeout(() => setCountdown((prev) => prev - 1), 1000);
    return () => clearTimeout(timer);
  }, [countdown]);

  // 10-minute (or API-provided) OTP validity countdown from generation to verify.
  useEffect(() => {
    if (otpExpired || success)
    {
      return;
    }
    const timer = setTimeout(() => setExpirySeconds((prev) => Math.max(0, prev - 1)), 1000);
    return () => clearTimeout(timer);
  }, [expirySeconds, otpExpired, success]);

  const otpValue = otp.join("");

  const handleChange = (index, value) => {
    const digit = value.replace(/\D/g, "").slice(-1);
    const next = [...otp];
    next[index] = digit;
    setOtp(next);
    setError("");

    if (digit && index < OTP_LENGTH - 1) {
      inputRefs.current[index + 1]?.focus();
    }
  };

  const handleKeyDown = (index, e) => {
    if (e.key === "Backspace" && !otp[index] && index > 0) {
      inputRefs.current[index - 1]?.focus();
    }
  };

  const handlePaste = (e) => {
    e.preventDefault();
    const pasted = e.clipboardData.getData("text").replace(/\D/g, "").slice(0, OTP_LENGTH);
    if (!pasted)
    {
      return;
    }

    const next = Array(OTP_LENGTH).fill("");
    pasted.split("").forEach((char, i) => {
      next[i] = char;
    });
    setOtp(next);
    setError("");

    const focusIndex = Math.min(pasted.length, OTP_LENGTH - 1);
    inputRefs.current[focusIndex]?.focus();
  };

  const handleVerify = async (e) => {
    e.preventDefault();
    setError("");

    if (otpExpired) {
      setError("This code has expired. Please request a new verification code.");
      return;
    }

    if (otpValue.length !== OTP_LENGTH) {
      setError("Please enter the full 6-digit code.");
      return;
    }

    if (!email) {
      setError("Email is missing. Please restart the verification flow.");
      return;
    }

    setLoading(true);

    try {
      const result = await verifyOtp({ email, otp: otpValue, purpose, sessionId });

      if (isResetFlow) {
        const nextSession = result?.sessionId || sessionId;
        const params = new URLSearchParams({
          email,
          sessionId: nextSession,
        });
        setSuccess(true);
        navigate(`/reset-password?${params.toString()}`, {
          replace: true,
          state: authLinkState(location),
        });
        return; // leave loading on until the page unmounts
      }

      if (!result?.token) {
        throw new Error("Verification succeeded but no session token was returned.");
      }

      const { destination } = persistAuthSession(result);
      setSuccess(true);
      navigate(destination, { replace: true });
    } catch (err) {
      console.error("OTP verify error:", err?.response?.data ?? err);
      setError(getApiErrorMessage(err, "Invalid or expired code. Please try again."));
      setLoading(false);
    }
  };

  const handleResend = async () => {
    if ((!otpExpired && countdown > 0) || !email)
    {
      return;
    }

    setResending(true);
    setError("");

    try {
      const result = await resendOtp({ email, purpose, sessionId });
      const params = new URLSearchParams(searchParams);
      if (result?.sessionId) {
        setSessionId(result.sessionId);
        params.set("sessionId", result.sessionId);
      }
      setOtp(Array(OTP_LENGTH).fill(""));
      setCountdown(RESEND_SECONDS);
      const nextExpiry =
        secondsUntilUtc(result?.expiresAtUtc) ??
        resolveOtpExpirySeconds(result);
      setExpirySeconds(nextExpiry);
      if (result?.expiresAtUtc) {
        params.set("expiresAtUtc", result.expiresAtUtc);
        params.delete("expiresInMinutes");
      } else {
        params.set("expiresInMinutes", String(Math.max(1, Math.round(nextExpiry / 60))));
      }
      navigate(`/verify-otp?${params.toString()}`, {
        replace: true,
        state: authLinkState(location),
      });
      inputRefs.current[0]?.focus();
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to resend code. Please try again."));
    } finally {
      setResending(false);
    }
  };

  return (
    <AuthPageShell onClose={exitAuth}>
      {!email ? (
        <div className="text-center py-4">
          <h1 className="text-xl font-bold text-blue-950">Missing email</h1>
          <p className="text-gray-500 text-sm mt-2">
            Start from forgot password or sign up to receive a verification code.
          </p>
          <Link
            to={isResetFlow ? "/forgot-password" : "/signup"}
            state={authLinkState(location)}
            className="inline-block mt-6 text-sm font-semibold text-blue-600 hover:text-blue-500 hover:underline"
          >
            {isResetFlow ? "Forgot password" : "Sign up"}
          </Link>
        </div>
      ) : success && isResetFlow ? (
        <div className="text-center py-8" role="status" aria-live="polite">
          <div className="mx-auto mb-6 h-10 w-10 animate-spin rounded-full border-4 border-blue-200 border-t-blue-600" />
          <h1 className="text-xl font-bold text-blue-950 tracking-tight">Code verified</h1>
          <p className="text-gray-500 text-sm mt-2">Opening password setup…</p>
        </div>
      ) : success && !isResetFlow ? (
        <div className="text-center py-4">
          <div className="w-14 h-14 bg-emerald-50 text-emerald-600 rounded-full flex items-center justify-center mx-auto mb-5 border border-emerald-200">
            <Check size={24} strokeWidth={2.5} aria-hidden="true" />
          </div>
          <h1 className="text-xl font-bold text-blue-950 tracking-tight">Email verified</h1>
          <p className="text-gray-500 text-sm mt-2">Taking you to your dashboard…</p>
        </div>
      ) : loading && isResetFlow ? (
        <div className="text-center py-8" role="status" aria-live="polite">
          <div className="mx-auto mb-6 h-10 w-10 animate-spin rounded-full border-4 border-blue-200 border-t-blue-600" />
          <h1 className="text-xl font-bold text-blue-950 tracking-tight">Verifying code</h1>
          <p className="text-gray-500 text-sm mt-2">Please wait…</p>
        </div>
      ) : (
        <>
          <div className="flex justify-center mb-6">
            <div className="w-12 h-12 rounded-2xl bg-blue-600 text-white flex items-center justify-center shadow-lg shadow-blue-600/20">
              <Shield size={20} strokeWidth={2} aria-hidden="true" />
            </div>
          </div>

          <div className="text-center mb-8">
            <h1 className="text-2xl sm:text-3xl font-bold text-blue-950 tracking-tight">
              {isResetFlow ? "Enter verification code" : "Verify your email"}
            </h1>
            <p className="text-gray-500 text-sm mt-2 leading-relaxed">
              Enter the 6-digit code sent to{" "}
              <span className="font-medium text-gray-800 break-all">{email}</span>
              {!isResetFlow
                ? ". Your account is created only after this code is verified."
                : null}
              {!isResetFlow && usernameFromSignup ? (
                <>
                  {" "}Your login username is{" "}
                  <span className="font-medium text-gray-800 break-all">{usernameFromSignup}</span>
                  .
                </>
              ) : null}
            </p>
            <p
              className={`mt-3 text-sm font-medium ${
                otpExpired ? "text-red-600" : expirySeconds <= 60 ? "text-amber-600" : "text-slate-600"
              }`}
              aria-live="polite"
            >
              {otpExpired
                ? "Code expired — request a new one"
                : `Code expires in ${formatMmSs(expirySeconds)}`}
            </p>
          </div>

          <form onSubmit={handleVerify} className="space-y-6">
            <div>
              <label className="block text-xs font-semibold uppercase tracking-wider text-slate-500 mb-3 text-center">
                Verification code
              </label>
              <div className="flex justify-center gap-2 sm:gap-3" onPaste={handlePaste}>
                {otp.map((digit, index) => (
                  <input
                    key={index}
                    ref={(el) => {
                      inputRefs.current[index] = el;
                    }}
                    type="text"
                    inputMode="numeric"
                    autoComplete={index === 0 ? "one-time-code" : "off"}
                    maxLength={1}
                    value={digit}
                    disabled={loading || resending || otpExpired}
                    onChange={(e) => handleChange(index, e.target.value)}
                    onKeyDown={(e) => handleKeyDown(index, e)}
                    className="w-11 h-12 sm:w-12 sm:h-14 text-center text-lg font-semibold bg-slate-50 text-gray-900 rounded-xl border border-gray-200 focus:outline-none focus:ring-2 focus:ring-blue-600 focus:border-blue-600 focus:bg-white transition duration-200 disabled:opacity-60"
                    aria-label={`Digit ${index + 1}`}
                  />
                ))}
              </div>
            </div>

            {error && (
              <div className="flex gap-3 bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded-xl text-sm">
                <span className="shrink-0">!</span>
                <p>{error}</p>
              </div>
            )}

            <button
              type="submit"
              disabled={loading || otpExpired || otpValue.length !== OTP_LENGTH}
              className="w-full bg-blue-600 hover:bg-blue-500 disabled:opacity-60 disabled:cursor-not-allowed text-white text-sm font-semibold py-3 px-4 rounded-xl transition shadow-md inline-flex items-center justify-center gap-2"
            >
              {loading ? (
                <>
                  <span className="h-4 w-4 animate-spin rounded-full border-2 border-white/40 border-t-white" />
                  Verifying...
                </>
              ) : isResetFlow ? (
                "Continue"
              ) : (
                "Verify & continue"
              )}
            </button>
          </form>

          <p className="text-center text-sm text-gray-500 mt-6">
            Didn&apos;t receive a code?{" "}
            {!otpExpired && countdown > 0 ? (
              <span className="text-gray-400">Resend in {countdown}s</span>
            ) : (
              <button
                type="button"
                onClick={handleResend}
                disabled={resending || loading}
                className="font-semibold text-blue-600 hover:text-blue-500 hover:underline disabled:opacity-60"
              >
                {resending ? "Sending..." : otpExpired ? "Request new code" : "Resend code"}
              </button>
            )}
          </p>
        </>
      )}

      {!loading && !success && (
        <div className="mt-8 text-center border-t border-gray-100 pt-6">
          <Link
            to={isResetFlow ? "/forgot-password" : "/signup"}
            state={authLinkState(location)}
            className="text-sm font-semibold text-blue-600 hover:text-blue-500 transition inline-flex items-center gap-1.5"
          >
            <span>←</span>
            {isResetFlow ? "Back to forgot password" : "Back to sign up"}
          </Link>
        </div>
      )}
    </AuthPageShell>
  );
}
