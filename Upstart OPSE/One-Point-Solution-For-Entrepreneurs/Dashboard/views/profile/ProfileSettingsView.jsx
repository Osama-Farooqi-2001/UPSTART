import React, { useState, useEffect, useRef } from "react";
import PageHeader from "../../components/common/PageHeader";
import { useProfile } from "../../hooks/useProfile";
import { normalizeRole, ROLES, isServiceProvider } from "../../constants/roles";
import UserAvatar from "../../../src/components/ui/UserAvatar";
import VerifiedBadge from "../../../src/components/ui/VerifiedBadge";
import {
  formatUserId,
  isValidNtn,
  normalizeNtn,
  NTN_FORMAT_MESSAGE,
  NTN_LOCKED_MESSAGE,
} from "../../../src/utils/profileUtils";
import { getApiSuccessMessage } from "../../../src/api/authApi";
import BankDetailsForm from "../../components/profiles/BankDetailsForm";

const inputClass =
  "w-full px-4 py-2 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500";

export default function ProfileSettingsView({ role }) {
  const {
    profile,
    loading,
    saving,
    error,
    saveProfile,
    uploadDocument,
    uploadAvatar,
    submitVerification,
  } = useProfile();
  const avatarInputRef = useRef(null);
  const [form, setForm] = useState({
    firstName: "",
    lastName: "",
    username: "",
    email: "",
    phone: "",
    bio: "",
    headline: "",
    domain: "",
    category: "",
    ntnNumber: "",
  });
  const [success, setSuccess] = useState("");
  const [localError, setLocalError] = useState("");

  const normalizedRole = normalizeRole(role);
  const isVendor = normalizedRole === ROLES.VENDOR;
  const isProvider = isServiceProvider(role);
  const ntnLocked = Boolean(profile?.ntnLocked || profile?.ntnNumber);

  useEffect(() => {
    if (!profile)
    {
      return;
    }
    setForm({
      firstName: profile.firstName ?? "",
      lastName: profile.lastName ?? "",
      username: profile.username ?? "",
      email: profile.email ?? "",
      phone: profile.phone ?? "",
      bio: profile.bio ?? "",
      headline: profile.headline ?? "",
      domain: profile.domain ?? "",
      category: profile.category ?? "",
      ntnNumber: profile.ntnNumber ?? "",
    });
  }, [profile]);

  const handleChange = (e) => {
    setForm((prev) => ({ ...prev, [e.target.name]: e.target.value }));
    setSuccess("");
    setLocalError("");
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setSuccess("");
    setLocalError("");
    if (isVendor && !ntnLocked) {
      const ntn = form.ntnNumber?.trim();
      if (ntn && !isValidNtn(ntn)) {
        setLocalError(NTN_FORMAT_MESSAGE);
        return;
      }
    }
    try {
      const result = await saveProfile({
        ...form,
        ntnNumber: ntnLocked ? form.ntnNumber : normalizeNtn(form.ntnNumber),
        ntnLocked,
      });
      setSuccess(getApiSuccessMessage(result, "Profile changes saved."));
    } catch (err) {
      setLocalError(err.message);
    }
  };

  const handleFile = async (e, documentType) => {
    const file = e.target.files?.[0];
    if (!file)
    {
      return;
    }
    setSuccess("");
    setLocalError("");
    try {
      const result = await uploadDocument(file, documentType);
      setSuccess(
        getApiSuccessMessage(result, `${String(documentType).toUpperCase()} uploaded successfully.`)
      );
    } catch (err) {
      setLocalError(err.message);
    }
    e.target.value = "";
  };

  const handleAvatarChange = async (e) => {
    const file = e.target.files?.[0];
    if (!file)
    {
      return;
    }
    if (!file.type.startsWith("image/")) {
      setLocalError("Please choose an image file (JPG, PNG, etc.).");
      return;
    }
    setSuccess("");
    setLocalError("");
    try {
      const result = await uploadAvatar(file);
      setSuccess(getApiSuccessMessage(result, "Profile picture updated."));
    } catch (err) {
      setLocalError(err.message);
    }
    e.target.value = "";
  };

  return (
    <>
      <PageHeader
        title={isProvider ? "Edit Gig Profile" : "Edit Profile"}
        icon="⚙️"
        subtitle="Update your photo, name, email, and verification documents."
      />
      <div className="bg-white rounded-xl shadow-md p-8 max-w-2xl">
        {loading ? (
          <p className="text-slate-500">Loading...</p>
        ) : (
          <form onSubmit={handleSubmit} className="space-y-6">
            <section className="flex flex-wrap items-center gap-5 pb-6 border-b border-slate-200">
              <UserAvatar user={profile} size="xl" showVerifiedBadge />
              <div className="flex-1 min-w-[200px] space-y-2">
                <p className="text-sm font-medium text-slate-900">Profile picture</p>
                <p className="text-xs text-slate-500">JPG or PNG, max ~5MB recommended.</p>
                <input
                  ref={avatarInputRef}
                  type="file"
                  accept="image/*"
                  className="hidden"
                  onChange={handleAvatarChange}
                />
                <button
                  type="button"
                  disabled={saving}
                  onClick={() => avatarInputRef.current?.click()}
                  className="px-4 py-2 text-sm font-semibold rounded-lg bg-slate-100 text-slate-800 hover:bg-slate-200 transition disabled:opacity-50"
                >
                  {saving ? "Uploading..." : "Upload photo"}
                </button>
                {profile?.isVerified && (
                  <div className="flex items-center gap-2 pt-1">
                    <VerifiedBadge user={profile} size="md" showLabel />
                  </div>
                )}
              </div>
            </section>

            <div>
              <label className="block text-sm font-medium text-slate-500 mb-1">User ID</label>
              <p className="font-mono text-sm text-slate-800 bg-slate-50 px-4 py-2 rounded-lg border border-slate-200">
                {formatUserId(profile?.userId)}
              </p>
              <p className="text-xs text-slate-400 mt-1">Your account identifier (cannot be changed).</p>
            </div>

            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="First name" name="firstName" value={form.firstName} onChange={handleChange} />
              <Field label="Last name" name="lastName" value={form.lastName} onChange={handleChange} />
            </div>

            <Field label="Email" name="email" type="email" value={form.email} onChange={handleChange} />
            <Field label="Username" name="username" value={form.username} onChange={handleChange} />
            <Field label="Phone" name="phone" value={form.phone} onChange={handleChange} />

            {isProvider && (
              <>
                <Field label="Professional headline" name="headline" value={form.headline} onChange={handleChange} />
                <Field label="Domain / specialty" name="domain" value={form.domain} onChange={handleChange} />
                <Field label="Category" name="category" value={form.category} onChange={handleChange} />
                <div>
                  <label className="block text-sm font-medium text-slate-900 mb-2">Bio</label>
                  <textarea
                    name="bio"
                    rows={4}
                    value={form.bio}
                    onChange={handleChange}
                    className={inputClass}
                    placeholder="Describe your services and experience..."
                  />
                </div>
              </>
            )}
            {isVendor && (
              <div>
                <Field
                  label="NTN Number (required for vendor verification)"
                  name="ntnNumber"
                  value={form.ntnNumber}
                  onChange={handleChange}
                  disabled={ntnLocked}
                  placeholder="1234567-8"
                />
                <p className="mt-1 text-xs text-slate-500">
                  {ntnLocked
                    ? NTN_LOCKED_MESSAGE
                    : "Accepted formats: 1234567-8, 9 digits, or 13 digits. Cannot be changed after saving."}
                </p>
              </div>
            )}

            <div className="grid gap-4 sm:grid-cols-2 pt-2">
              <UploadField label="CNIC (front/back)" onChange={(e) => handleFile(e, "cnic")} />
              {isVendor && (
                <UploadField label="NTN document" onChange={(e) => handleFile(e, "ntn")} />
              )}
            </div>

            {(localError || error) && (
              <p className="text-sm text-red-600">{localError || error}</p>
            )}
            {success && <p className="text-sm text-green-600">{success}</p>}

            <div className="flex flex-col sm:flex-row gap-3 pt-2">
              <button
                type="submit"
                disabled={saving}
                className="flex-1 px-4 py-2 bg-blue-500 text-white rounded-lg hover:bg-blue-600 transition disabled:bg-slate-400"
              >
                {saving ? "Saving..." : "Save Profile"}
              </button>
              <button
                type="button"
                disabled={saving}
                onClick={async () => {
                  setLocalError("");
                  setSuccess("");
                  try {
                    const result = await submitVerification();
                    setSuccess(
                      getApiSuccessMessage(result, "Profile submitted for admin verification.")
                    );
                  } catch (err) {
                    setLocalError(err.message);
                  }
                }}
                className="flex-1 px-4 py-2 bg-emerald-600 text-white rounded-lg hover:bg-emerald-500 transition disabled:bg-slate-400"
              >
                Submit for verification
              </button>
            </div>
            {profile?.verificationStatus && (
              <p className="text-xs text-slate-500 text-center">
                Current status: <span className="font-semibold">{profile.verificationStatus}</span>
              </p>
            )}
          </form>
        )}
      </div>

      {isProvider && (
        <div className="mt-6 max-w-2xl rounded-xl bg-white p-8 shadow-md">
          <h2 className="mb-4 text-lg font-semibold text-slate-900">Payout details</h2>
          <BankDetailsForm />
        </div>
      )}
    </>
  );
}

function Field({ label, name, value, onChange, type = "text", disabled = false, placeholder }) {
  return (
    <div>
      <label className="block text-sm font-medium text-slate-900 mb-2">{label}</label>
      <input
        type={type}
        name={name}
        value={value}
        onChange={onChange}
        disabled={disabled}
        placeholder={placeholder}
        className={`${inputClass} disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-600`}
      />
    </div>
  );
}

function UploadField({ label, onChange }) {
  return (
    <div>
      <label className="block text-sm font-medium text-slate-900 mb-2">{label}</label>
      <input
        type="file"
        accept="image/*,.pdf"
        onChange={onChange}
        className="block w-full text-sm text-slate-600 file:mr-3 file:py-2 file:px-4 file:rounded-lg file:border-0 file:bg-blue-50 file:text-blue-700"
      />
    </div>
  );
}
