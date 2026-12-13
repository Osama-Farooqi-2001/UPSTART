import React, { useEffect, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import {
  fetchAdminUserProfile,
  openProtectedDocument,
  updateAdminUserProfile,
} from "../../../src/api/adminApi";
import {
  approveVerification,
  rejectVerification,
} from "../../../src/api/verificationApi";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  isValidNtn,
  normalizeNtn,
  NTN_FORMAT_MESSAGE,
  NTN_LOCKED_MESSAGE,
} from "../../../src/utils/profileUtils";

const inputClass =
  "w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-600";

export default function AdminUserProfileView({ userId, onNavigate }) {
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [bundle, setBundle] = useState(null);
  const [form, setForm] = useState({
    firstName: "",
    middleName: "",
    lastName: "",
    email: "",
    phone: "",
    address: "",
    cnic: "",
    ntnNumber: "",
    bio: "",
    category: "",
    domain: "",
  });

  const load = async () => {
    if (!userId)
    {
      return;
    }
    setLoading(true);
    setError("");
    try {
      const data = await fetchAdminUserProfile(userId);
      setBundle(data);
      const p = data?.profile ?? data ?? {};
      setForm({
        firstName: p.firstName ?? "",
        middleName: p.middleName ?? "",
        lastName: p.lastName ?? "",
        email: p.email ?? "",
        phone: p.phone ?? p.displayPhone ?? p.phoneNumber ?? "",
        address: p.address ?? "",
        cnic: p.cnic ?? "",
        ntnNumber: p.ntnNumber ?? "",
        bio: p.bio ?? "",
        category: p.category ?? "",
        domain: p.domain ?? "",
      });
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load user profile."));
      setBundle(null);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [userId]);

  const profile = bundle?.profile ?? {};
  const status = String(profile.verificationStatus ?? "").toLowerCase();
  const requiresNtn = Boolean(profile.requiresNtn);
  const ntnLocked = Boolean(profile.ntnLocked || profile.ntnNumber);
  const docs = bundle?.documents ?? {};
  const history = bundle?.rejectionHistory ?? [];

  const handleChange = (e) => {
    const { name, value } = e.target;
    setForm((prev) => ({ ...prev, [name]: value }));
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    setError("");
    setMessage("");
    try {
      if (requiresNtn && !ntnLocked && form.ntnNumber.trim() && !isValidNtn(form.ntnNumber)) {
        throw new Error(NTN_FORMAT_MESSAGE);
      }
      await updateAdminUserProfile(userId, {
        firstName: form.firstName,
        middleName: form.middleName,
        lastName: form.lastName,
        email: form.email,
        displayPhone: form.phone,
        phone: form.phone,
        address: form.address,
        cnic: form.cnic,
        ntnNumber: requiresNtn && !ntnLocked ? normalizeNtn(form.ntnNumber) : undefined,
        bio: form.bio,
        category: form.category,
        domain: form.domain,
      });
      setMessage("Profile updated.");
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, err?.message || "Unable to save profile."));
    } finally {
      setSaving(false);
    }
  };

  const handleOpenDocument = async (url) => {
    setError("");
    try {
      await openProtectedDocument(url);
    } catch (err) {
      setError(getApiErrorMessage(err, err?.message || "Unable to open document."));
    }
  };

  const handleVerify = async () => {
    setError("");
    setMessage("");
    try {
      await approveVerification(userId, "Verified by admin");
      setMessage("User verified.");
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Verification failed."));
    }
  };

  const handleReject = async () => {
    const reason = (window.prompt("Rejection reason (required):") ?? "").trim();
    if (!reason) {
      setError("A rejection reason is required.");
      return;
    }
    setError("");
    setMessage("");
    try {
      await rejectVerification(userId, reason);
      setMessage("User rejected.");
      await load();
    } catch (err) {
      setError(getApiErrorMessage(err, "Rejection failed."));
    }
  };

  if (!userId) {
    return (
      <>
        <PageHeader title="User profile" icon="👤" />
        <p className="text-sm text-slate-500">No user selected.</p>
      </>
    );
  }

  return (
    <>
      <PageHeader
        title={profile.fullName || profile.username || "User profile"}
        icon="👤"
        subtitle={`${profile.role ?? ""} · ${profile.verificationStatus ?? "Unverified"}`}
      />

      <div className="mb-4 flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => onNavigate?.("/users")}
          className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
        >
          Back to users
        </button>
        {status !== "verified" && (
          <>
            <button
              type="button"
              onClick={handleVerify}
              className="rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-500"
            >
              Verify
            </button>
            <button
              type="button"
              onClick={handleReject}
              className="rounded-xl bg-red-600 px-4 py-2 text-sm font-semibold text-white hover:bg-red-500"
            >
              Reject
            </button>
          </>
        )}
      </div>

      {error && <p className="mb-4 text-sm text-red-600">{error}</p>}
      {message && <p className="mb-4 text-sm text-emerald-700">{message}</p>}

      {loading ? (
        <div className="rounded-xl bg-white p-8 text-center text-slate-500 shadow-md">Loading...</div>
      ) : (
        <div className="grid gap-5 lg:grid-cols-12">
          <form onSubmit={handleSave} className="space-y-4 rounded-xl bg-white p-6 shadow-md lg:col-span-7">
            <h3 className="text-base font-semibold text-slate-900">Editable details</h3>
            <div className="grid gap-3 md:grid-cols-2">
              <label className="text-sm">First name<input name="firstName" value={form.firstName} onChange={handleChange} className={inputClass} /></label>
              <label className="text-sm">Last name<input name="lastName" value={form.lastName} onChange={handleChange} className={inputClass} /></label>
              <label className="text-sm">Middle name<input name="middleName" value={form.middleName} onChange={handleChange} className={inputClass} /></label>
              <label className="text-sm">Email<input name="email" value={form.email} onChange={handleChange} className={inputClass} /></label>
              <label className="text-sm">Phone<input name="phone" value={form.phone} onChange={handleChange} className={inputClass} /></label>
              <label className="text-sm">Address<input name="address" value={form.address} onChange={handleChange} className={inputClass} /></label>
              <label className="text-sm">CNIC<input name="cnic" value={form.cnic} onChange={handleChange} className={inputClass} /></label>
              {requiresNtn && (
                <label className="text-sm md:col-span-2">
                  NTN
                  <input
                    name="ntnNumber"
                    value={form.ntnNumber}
                    onChange={handleChange}
                    disabled={ntnLocked}
                    placeholder="1234567-8"
                    className={inputClass}
                  />
                  <span className="mt-1 block text-xs text-slate-500">
                    {ntnLocked ? NTN_LOCKED_MESSAGE : NTN_FORMAT_MESSAGE}
                  </span>
                </label>
              )}
              <label className="text-sm">Category<input name="category" value={form.category} onChange={handleChange} className={inputClass} /></label>
              <label className="text-sm">Domain<input name="domain" value={form.domain} onChange={handleChange} className={inputClass} /></label>
            </div>
            <label className="block text-sm">Bio<textarea name="bio" value={form.bio} onChange={handleChange} className={`${inputClass} min-h-24`} /></label>
            <p className="text-xs text-slate-500">Username is read-only: {profile.username ?? "—"}</p>
            <button
              type="submit"
              disabled={saving}
              className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500 disabled:opacity-60"
            >
              {saving ? "Saving..." : "Save profile"}
            </button>
          </form>

          <div className="space-y-5 lg:col-span-5">
            <section className="rounded-xl bg-white p-6 shadow-md">
              <h3 className="text-base font-semibold text-slate-900">Verification</h3>
              <dl className="mt-3 space-y-2 text-sm">
                <div className="flex justify-between gap-3"><dt className="text-slate-500">Status</dt><dd className="font-medium">{profile.verificationStatus ?? "—"}</dd></div>
                <div className="flex justify-between gap-3"><dt className="text-slate-500">Verified on</dt><dd>{profile.verifiedDate || profile.verifiedAt || "—"}</dd></div>
                <div className="flex justify-between gap-3">
                  <dt className="text-slate-500">Verified by</dt>
                  <dd>
                    {(() => {
                      const label = profile.verifiedByName || profile.verifiedBy;
                      if (!label) return "—";
                      // Never show a raw verifier user id in the UI.
                      const looksLikeGuid =
                        /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(
                          String(label)
                        );
                      return looksLikeGuid ? "—" : label;
                    })()}
                  </dd>
                </div>
                <div className="flex justify-between gap-3"><dt className="text-slate-500">Profile complete</dt><dd>{profile.isProfileComplete ? "Yes" : "No"}</dd></div>
              </dl>
            </section>

            <section className="rounded-xl bg-white p-6 shadow-md">
              <h3 className="text-base font-semibold text-slate-900">Documents</h3>
              <ul className="mt-3 space-y-2 text-sm">
                <li>
                  CNIC front:{" "}
                  {docs.cnicFrontDocumentUrl || docs.cnicDocumentUrl || profile.cnicFrontDocumentUrl ? (
                    <button
                      type="button"
                      className="text-blue-700 underline"
                      onClick={() =>
                        handleOpenDocument(
                          docs.cnicFrontDocumentUrl ||
                            docs.cnicDocumentUrl ||
                            profile.cnicFrontDocumentUrl
                        )
                      }
                    >
                      Open
                    </button>
                  ) : (
                    "—"
                  )}
                </li>
                <li>
                  CNIC back:{" "}
                  {docs.cnicBackDocumentUrl || profile.cnicBackDocumentUrl ? (
                    <button
                      type="button"
                      className="text-blue-700 underline"
                      onClick={() =>
                        handleOpenDocument(
                          docs.cnicBackDocumentUrl || profile.cnicBackDocumentUrl
                        )
                      }
                    >
                      Open
                    </button>
                  ) : (
                    "—"
                  )}
                </li>
                <li>NTN: {docs.ntnNumber || profile.ntnNumber || "—"}</li>
              </ul>
            </section>

            <section className="rounded-xl bg-white p-6 shadow-md">
              <h3 className="text-base font-semibold text-slate-900">Rejection history</h3>
              {history.length === 0 ? (
                <p className="mt-2 text-sm text-slate-500">No rejection records.</p>
              ) : (
                <ul className="mt-3 space-y-3">
                  {history.map((row) => (
                    <li key={row.id ?? `${row.rejectedAtUtc}-${row.reason}`} className="rounded-lg border border-slate-100 p-3 text-sm">
                      <p className="font-medium text-slate-800">{row.reason || "—"}</p>
                      <p className="mt-1 text-xs text-slate-500">{row.rejectedAtUtc} · {row.rejectedBy}</p>
                    </li>
                  ))}
                </ul>
              )}
            </section>
          </div>
        </div>
      )}
    </>
  );
}
