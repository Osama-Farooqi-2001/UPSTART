import { useState, useEffect, useCallback } from "react";
import {
  fetchMyProfile,
  updateMyProfile,
  uploadProfileDocument,
  uploadProfilePicture,
  submitProfileVerification,
  fetchMyPricing,
  updateMyPricing,
} from "../../src/api/profilesApi";
import { buildProfileUpdatePayload } from "../../src/utils/profileUtils";
import { getApiErrorMessage, showApiAlert } from "../../src/api/authApi";
import { isServiceProvider } from "../constants/roles";

export function useProfile() {
  const [profile, setProfile] = useState(null);
  const [pricing, setPricing] = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  const refresh = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const profileData = await fetchMyProfile();
      setProfile(profileData);

      // Entrepreneurs (and admins) do not own service offerings / pricing.
      if (isServiceProvider(profileData?.role ?? localStorage.getItem("role"))) {
        const pricingData = await fetchMyPricing().catch(() => []);
        setPricing(pricingData);
      } else {
        setPricing([]);
      }
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load profile."));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    refresh();
  }, [refresh]);

  const saveProfile = useCallback(async (formOrPayload) => {
    setSaving(true);
    setError("");
    const payload =
      formOrPayload?.firstName !== undefined || formOrPayload?.email !== undefined
        ? buildProfileUpdatePayload(formOrPayload, {
            ntnLocked: Boolean(
              formOrPayload?.ntnLocked ?? profile?.ntnLocked ?? profile?.ntnNumber
            ),
          })
        : formOrPayload;
    try {
      const updated = await updateMyProfile(payload);
      setProfile(updated);
      showApiAlert(updated, "Profile changes saved.");
      return updated;
    } catch (err) {
      const msg = getApiErrorMessage(err, "Unable to save profile.");
      setError(msg);
      throw new Error(msg);
    } finally {
      setSaving(false);
    }
  }, [profile?.ntnLocked, profile?.ntnNumber]);

  const uploadDocument = useCallback(async (file, documentType) => {
    setSaving(true);
    setError("");
    try {
      const result = await uploadProfileDocument(file, documentType);
      showApiAlert(result, `${String(documentType).toUpperCase()} uploaded successfully.`);
      await refresh();
      return result;
    } catch (err) {
      const msg = getApiErrorMessage(err, "Upload failed.");
      setError(msg);
      throw new Error(msg);
    } finally {
      setSaving(false);
    }
  }, [refresh]);

  const uploadAvatar = useCallback(async (file) => {
    setSaving(true);
    setError("");
    try {
      const updated = await uploadProfilePicture(file);
      if (updated?.userId)
      {
        setProfile(updated);
      }
      else await refresh();
      showApiAlert(updated, "Profile picture updated.");
      return updated;
    } catch (err) {
      const msg = getApiErrorMessage(err, "Profile picture upload failed.");
      setError(msg);
      throw new Error(msg);
    } finally {
      setSaving(false);
    }
  }, [refresh]);

  const savePricing = useCallback(async (items, options = {}) => {
    setSaving(true);
    setError("");
    try {
      const updated = await updateMyPricing(items);
      setPricing(updated?.items ?? items);
      if (options.alert !== false) {
        showApiAlert(updated, "Pricing changes saved.");
      }
      return updated;
    } catch (err) {
      const msg = getApiErrorMessage(err, "Unable to save pricing.");
      setError(msg);
      throw new Error(msg);
    } finally {
      setSaving(false);
    }
  }, []);

  const submitVerification = useCallback(async () => {
    setSaving(true);
    setError("");
    try {
      const result = await submitProfileVerification();
      showApiAlert(result, "Profile submitted for admin verification.");
      await refresh();
      return result;
    } catch (err) {
      const msg = getApiErrorMessage(err, "Unable to submit for verification.");
      setError(msg);
      throw new Error(msg);
    } finally {
      setSaving(false);
    }
  }, [refresh]);

  return {
    profile,
    pricing,
    loading,
    saving,
    error,
    refresh,
    saveProfile,
    uploadDocument,
    uploadAvatar,
    submitVerification,
    savePricing,
  };
}
