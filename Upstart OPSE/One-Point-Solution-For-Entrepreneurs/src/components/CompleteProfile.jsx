import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import API from '../api/api';
import {
  fetchMyProfile,
  fetchProfileRequirements,
  updateMyProfile,
  uploadProfilePicture,
  uploadCnic,
  uploadCnicBack,
  submitProfileVerification,
} from '../api/profilesApi';
import { getDashboardByRole, normalizeDashboardRole, skipsProfileCompletion } from '../utils/dashboardUtils';
import { showApiAlert } from '../api/authApi';
import {
  isValidNtn,
  normalizeNtn,
  NTN_FORMAT_MESSAGE,
  NTN_LOCKED_MESSAGE,
} from '../utils/profileUtils';
import BankDetailsForm from '../../Dashboard/components/profiles/BankDetailsForm';

const inputClass = 'w-full rounded-xl border border-slate-300 bg-white px-4 py-3 text-sm text-slate-900 shadow-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-600';

export default function CompleteProfile() {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [booting, setBooting] = useState(true);
  const [error, setError] = useState('');
  const [requiresNtn, setRequiresNtn] = useState(false);
  const [ntnLocked, setNtnLocked] = useState(false);
  const [requiresVendorService, setRequiresVendorService] = useState(false);
  const [allowsBankDetails, setAllowsBankDetails] = useState(false);
  const [roleName, setRoleName] = useState('');
  const [requiredFields, setRequiredFields] = useState([]);
  const [profileImage, setProfileImage] = useState(null);
  const [cnicFront, setCnicFront] = useState(null);
  const [cnicBack, setCnicBack] = useState(null);
  const [hasExistingPicture, setHasExistingPicture] = useState(false);
  const [hasExistingCnicFront, setHasExistingCnicFront] = useState(false);
  const [hasExistingCnicBack, setHasExistingCnicBack] = useState(false);
  const [form, setForm] = useState({
    firstName: '',
    middleName: '',
    lastName: '',
    email: '',
    phone: '',
    address: '',
    cnic: '',
    ntnNumber: '',
    category: '',
    domain: '',
    bio: '',
    hourlyRate: '',
  });
  const isMentor = roleName === 'mentor';
  const isEntrepreneur = roleName === 'entrepreneur';

  useEffect(() => {
    const token = localStorage.getItem('token');
    if (!token) {
      navigate('/login', { replace: true });
      return;
    }

    const role = localStorage.getItem('role') ?? '';
    const isSuperAdmin = localStorage.getItem('isSuperAdmin') === 'true';
    if (skipsProfileCompletion(role, isSuperAdmin)) {
      localStorage.setItem('requiresProfileCompletion', 'false');
      navigate(getDashboardByRole(role, isSuperAdmin), { replace: true });
      return;
    }

    let cancelled = false;
    (async () => {
      try {
        const [profile, requirements] = await Promise.all([
          fetchMyProfile(),
          fetchProfileRequirements(),
        ]);

        if (cancelled)
        {
          return;
        }

        if (requirements?.profileCompleted || profile?.isProfileComplete) {
          localStorage.setItem('requiresProfileCompletion', 'false');
          navigate(getDashboardByRole(role, isSuperAdmin), { replace: true });
          return;
        }

        const roleName = normalizeDashboardRole(
          requirements?.role ?? profile?.role ?? localStorage.getItem('role') ?? ''
        );
        const vendorService =
          Boolean(requirements?.requiresVendorServiceFields ?? profile?.requiresVendorServiceFields) ||
          roleName === 'vendor';

        setRequiresNtn(Boolean(requirements?.requiresNtn ?? profile?.requiresNtn));
        setRequiresVendorService(vendorService);
        setAllowsBankDetails(Boolean(requirements?.allowsBankDetails ?? profile?.allowsBankDetails));
        setRoleName(roleName);
        setRequiredFields(requirements?.requiredFields ?? profile?.requiredFields ?? []);
        setNtnLocked(Boolean(profile?.ntnLocked || profile?.ntnNumber));
        setHasExistingPicture(Boolean(profile?.profileImageUrl));
        setHasExistingCnicFront(Boolean(profile?.cnicFrontDocumentUrl || profile?.cnicDocumentUrl));
        setHasExistingCnicBack(Boolean(profile?.cnicBackDocumentUrl));
        setForm({
          firstName: profile.firstName ?? '',
          middleName: profile.middleName ?? '',
          lastName: profile.lastName ?? '',
          email: profile.email ?? '',
          phone: profile.phone ?? profile.displayPhone ?? profile.phoneNumber ?? '',
          address: profile.address ?? '',
          cnic: profile.cnic ?? '',
          ntnNumber: profile.ntnNumber ?? '',
          category: profile.category ?? '',
          domain: profile.domain ?? '',
          bio: profile.bio ?? '',
          hourlyRate:
            profile.hourlyRate != null && Number(profile.hourlyRate) > 0
              ? String(profile.hourlyRate)
              : '',
        });
      } catch (err) {
        if (!cancelled) {
          setError(err?.response?.data?.message || 'Unable to load your profile.');
        }
      } finally {
        if (!cancelled)
        {
          setBooting(false);
        }
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [navigate]);

  const isRequired = (field) => requiredFields.includes(field);

  const handleChange = (e) => {
    const { name, value } = e.target;
    setForm((prev) => ({ ...prev, [name]: value }));
    setError('');
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    setError('');

    try {
      if (!form.firstName.trim() || !form.lastName.trim()) {
        throw new Error('First name and last name are required.');
      }
      if (isRequired('ProfilePicture') && !profileImage && !hasExistingPicture) {
        throw new Error('Profile picture is required.');
      }
      if (isRequired('CnicFront') && !cnicFront && !hasExistingCnicFront) {
        throw new Error('CNIC front PDF is required.');
      }
      if (isRequired('CnicBack') && !cnicBack && !hasExistingCnicBack) {
        throw new Error('CNIC back PDF is required.');
      }
      if ((requiresNtn || isRequired('Ntn') || isRequired('NtnNumber')) && !form.ntnNumber.trim()) {
        throw new Error('NTN number is required for your role.');
      }
      if (requiresNtn && form.ntnNumber.trim() && !ntnLocked && !isValidNtn(form.ntnNumber)) {
        throw new Error(NTN_FORMAT_MESSAGE);
      }
      if (requiresVendorService && !form.category.trim()) {
        throw new Error('Service category is required for vendors.');
      }
      if (requiresVendorService && !form.domain.trim()) {
        throw new Error('Domain is required for vendors.');
      }

      if (isMentor && form.hourlyRate.trim()) {
        const rate = Number(form.hourlyRate);
        if (!Number.isFinite(rate) || rate < 0) {
          throw new Error('Enter a valid session hourly rate (PKR), or leave it blank for now.');
        }
      }

      const saved = await updateMyProfile({
        firstName: form.firstName,
        middleName: form.middleName,
        lastName: form.lastName,
        email: form.email,
        displayPhone: form.phone,
        phone: form.phone,
        address: form.address,
        cnic: form.cnic,
        // Omit NTN when already locked so the API cannot treat it as a change.
        ntnNumber: requiresNtn && !ntnLocked ? normalizeNtn(form.ntnNumber) : undefined,
        category: requiresVendorService ? form.category : undefined,
        domain: requiresVendorService ? form.domain : undefined,
        bio: form.bio,
        hourlyRate:
          isMentor && form.hourlyRate.trim()
            ? Number(form.hourlyRate)
            : undefined,
      });
      showApiAlert(saved, 'Profile changes saved.');

      if (profileImage) {
        const pic = await uploadProfilePicture(profileImage);
        showApiAlert(pic, 'Profile picture updated.');
      }
      if (cnicFront) {
        const front = await uploadCnic(cnicFront);
        showApiAlert(front, 'CNIC front document uploaded.');
      }
      if (cnicBack) {
        const back = await uploadCnicBack(cnicBack);
        showApiAlert(back, 'CNIC back document uploaded.');
      }

      try {
        const submitted = await submitProfileVerification();
        showApiAlert(submitted, 'Profile submitted for admin verification.');
      } catch (submitErr) {
        console.warn('Submit verification skipped/failed:', submitErr?.response?.data ?? submitErr);
      }

      const status = await fetchProfileRequirements();
      const stillRequired =
        status?.requiresProfileCompletion === true ||
        status?.isComplete === false ||
        status?.profileCompleted === false;

      if (stillRequired) {
        const missing = (status?.missingFields ?? []).join(', ');
        setError(
          missing
            ? `Please complete: ${missing}`
            : 'Mandatory profile fields are still incomplete.'
        );
        return;
      }

      const dashboard = await API.get('/dashboard/me');
      const role = normalizeDashboardRole(dashboard.data?.role ?? localStorage.getItem('role') ?? 'User');
      const route =
        dashboard.data?.dashboardRoute ||
        getDashboardByRole(role, dashboard.data?.isSuperAdmin ?? localStorage.getItem('isSuperAdmin') === 'true');

      localStorage.setItem('role', role);
      localStorage.setItem('dashboardRoute', route);
      localStorage.setItem('requiresProfileCompletion', 'false');

      navigate(route || '/dashboard', { replace: true });
    } catch (err) {
      setError(err?.response?.data?.message || err?.message || 'Unable to save your profile right now.');
    } finally {
      setLoading(false);
    }
  };

  if (booting) {
    return (
      <main className="min-h-screen bg-slate-100 px-4 py-10 text-slate-900">
        <div className="mx-auto max-w-3xl rounded-3xl bg-white p-8 shadow-xl ring-1 ring-slate-200 text-sm text-slate-500">
          Loading your profile...
        </div>
      </main>
    );
  }

  return (
    <main className="min-h-screen bg-slate-100 px-4 py-10 text-slate-900">
      <div className="mx-auto max-w-3xl rounded-3xl bg-white p-8 shadow-xl ring-1 ring-slate-200">
        <p className="text-xs uppercase tracking-[0.25em] text-blue-600">Profile completion</p>
        <h1 className="mt-3 text-3xl font-bold">Complete your account setup</h1>
        <p className="mt-2 text-sm text-slate-500">Finish the required profile details to unlock your dashboard.</p>

        {isMentor && (
          <div className="mt-4 rounded-xl border border-blue-100 bg-blue-50 px-4 py-3 text-sm text-blue-900">
            Mentors use fixed daily session slots (10:00–14:30 PKT, 45 minutes). Add a session rate and
            bank details below so entrepreneurs can book and pay you after admin verification.
          </div>
        )}
        {isEntrepreneur && (
          <div className="mt-4 rounded-xl border border-emerald-100 bg-emerald-50 px-4 py-3 text-sm text-emerald-900">
            After you finish this step you can book verified mentors from Discover → Book 1-on-1 Session.
            Slots are fixed in Pakistan time (six 45-minute windows each day).
          </div>
        )}

        <form onSubmit={handleSubmit} className="mt-8 space-y-5">
          <div className="grid gap-5 md:grid-cols-2">
            <label className="text-sm text-slate-700">First name{isRequired('FirstName') ? ' *' : ''}<input name="firstName" required={isRequired('FirstName')} value={form.firstName} onChange={handleChange} className={inputClass} placeholder="First name" /></label>
            <label className="text-sm text-slate-700">Last name{isRequired('LastName') ? ' *' : ''}<input name="lastName" required={isRequired('LastName')} value={form.lastName} onChange={handleChange} className={inputClass} placeholder="Last name" /></label>
            <label className="text-sm text-slate-700">Middle name<input name="middleName" value={form.middleName} onChange={handleChange} className={inputClass} placeholder="Optional" /></label>
            <label className="text-sm text-slate-700">Email<input name="email" type="email" value={form.email} onChange={handleChange} className={inputClass} placeholder="name@example.com" /></label>
            <label className="text-sm text-slate-700">Phone{isRequired('Phone') ? ' *' : ''}<input name="phone" required={isRequired('Phone')} value={form.phone} onChange={handleChange} className={inputClass} placeholder="Phone number" /></label>
            <label className="text-sm text-slate-700">Address{isRequired('Address') ? ' *' : ''}<input name="address" required={isRequired('Address')} value={form.address} onChange={handleChange} className={inputClass} placeholder="Street address" /></label>
            <label className="text-sm text-slate-700">CNIC{isRequired('Cnic') ? ' *' : ''}<input name="cnic" required={isRequired('Cnic')} value={form.cnic} onChange={handleChange} className={inputClass} placeholder="12345-1234567-1" /></label>
            {requiresNtn && (
              <label className="text-sm text-slate-700">
                NTN *
                <input
                  name="ntnNumber"
                  required
                  value={form.ntnNumber}
                  onChange={handleChange}
                  disabled={ntnLocked}
                  className={inputClass}
                  placeholder="1234567-8"
                />
                <span className="mt-1 block text-xs text-slate-500">
                  {ntnLocked
                    ? NTN_LOCKED_MESSAGE
                    : 'Formats: 1234567-8, 9 digits, or 13 digits. Locked after first save.'}
                </span>
              </label>
            )}
            {requiresVendorService && (
              <>
                <label className="text-sm text-slate-700">Service *<input name="category" required value={form.category} onChange={handleChange} className={inputClass} placeholder="e.g. Retail / Supplies" /></label>
                <label className="text-sm text-slate-700">Domain *<input name="domain" required value={form.domain} onChange={handleChange} className={inputClass} placeholder="e.g. Electronics / Fashion" /></label>
              </>
            )}
          </div>
          <label className="block text-sm text-slate-700">Bio<textarea name="bio" value={form.bio} onChange={handleChange} className={`${inputClass} min-h-28`} placeholder="Tell us about yourself (optional)" /></label>

          {isMentor && (
            <label className="block text-sm text-slate-700">
              Session hourly rate (PKR)
              <input
                name="hourlyRate"
                type="number"
                min="0"
                step="100"
                value={form.hourlyRate}
                onChange={handleChange}
                className={inputClass}
                placeholder="e.g. 3000"
              />
              <span className="mt-1 block text-xs text-slate-500">
                Used to price 45-minute bookings. You can also publish a session offering later under
                Service Pricing.
              </span>
            </label>
          )}

          <div className="grid gap-5 md:grid-cols-3">
            <label className="text-sm text-slate-700">
              Profile photo{isRequired('ProfilePicture') ? ' *' : ''}
              <input type="file" accept="image/jpeg,image/png,image/webp,.jpg,.jpeg,.png,.webp" onChange={(e) => setProfileImage(e.target.files?.[0] ?? null)} className="mt-1.5 block w-full text-sm text-slate-600 file:mr-4 file:rounded-lg file:border-0 file:bg-blue-50 file:px-4 file:py-2 file:text-sm file:font-semibold file:text-blue-700 hover:file:bg-blue-100" />
            </label>
            <label className="text-sm text-slate-700">
              CNIC front (PDF){isRequired('CnicFront') ? ' *' : ''}
              <input type="file" accept="application/pdf,.pdf" onChange={(e) => setCnicFront(e.target.files?.[0] ?? null)} className="mt-1.5 block w-full text-sm text-slate-600 file:mr-4 file:rounded-lg file:border-0 file:bg-blue-50 file:px-4 file:py-2 file:text-sm file:font-semibold file:text-blue-700 hover:file:bg-blue-100" />
            </label>
            <label className="text-sm text-slate-700">
              CNIC back (PDF){isRequired('CnicBack') ? ' *' : ''}
              <input type="file" accept="application/pdf,.pdf" onChange={(e) => setCnicBack(e.target.files?.[0] ?? null)} className="mt-1.5 block w-full text-sm text-slate-600 file:mr-4 file:rounded-lg file:border-0 file:bg-blue-50 file:px-4 file:py-2 file:text-sm file:font-semibold file:text-blue-700 hover:file:bg-blue-100" />
            </label>
          </div>

          {error && <p className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</p>}
          <button type="submit" disabled={loading} className="w-full rounded-xl bg-blue-600 px-4 py-3 text-sm font-semibold text-white shadow-md hover:bg-blue-500 disabled:opacity-60">{loading ? 'Saving...' : 'Save and continue'}</button>
        </form>

        {allowsBankDetails && (
          <div className="mt-8 rounded-2xl border border-slate-200 bg-slate-50 p-5">
            <BankDetailsForm
              embedded
              title={isMentor ? 'IBFT bank details (recommended for bookings)' : 'IBFT bank details (recommended)'}
            />
          </div>
        )}
      </div>
    </main>
  );
}
