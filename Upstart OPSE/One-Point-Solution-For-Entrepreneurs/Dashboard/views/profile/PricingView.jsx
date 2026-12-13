import React, { useState, useEffect, useCallback } from "react";
import PageHeader from "../../components/common/PageHeader";
import PricingEditor, { createDefaultOffering } from "../../components/profiles/PricingEditor";
import { useProfile } from "../../hooks/useProfile";
import { archiveService, createOrUpdateService, fetchMyServices } from "../../../src/api/servicesApi";
import { getApiErrorMessage, getApiSuccessMessage, showApiAlert } from "../../../src/api/authApi";
import { isServiceProvider, normalizeRole, ROLES } from "../../constants/roles";

export default function PricingView() {
  const { savePricing, loading: profileLoading } = useProfile();
  const role = normalizeRole(localStorage.getItem("role"));
  const forMentor = role === ROLES.MENTOR || role === "mentor";
  const [offering, setOffering] = useState(() => createDefaultOffering({ forMentor }));
  const [draftOfferings, setDraftOfferings] = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState("");
  const canManagePricing = isServiceProvider(localStorage.getItem("role"));

  const loadServices = useCallback(async () => {
    if (!canManagePricing) {
      setLoading(false);
      setMessage("Service pricing is only available for Mentors, Vendors, Marketing, and Couriers.");
      return;
    }
    setLoading(true);
    try {
      const items = await fetchMyServices();
      const drafts = items.filter((o) => o.savedAsDraft);
      setDraftOfferings(drafts);
      const primary = items.find((o) => !o.savedAsDraft) ?? items[0];
      if (primary) {
        setOffering({
          title: primary.title,
          description: primary.description,
          category: primary.category,
          domain: primary.domain ?? "",
          basePrice: primary.basePrice,
          priceUnit: primary.priceUnit ?? (forMentor ? "session" : "project"),
          savedAsDraft: primary.savedAsDraft,
          pricingTiers:
            primary.pricingTiers?.length >= 2
              ? primary.pricingTiers.map((t, i) => ({
                  id: t.id ?? `tier-${i}`,
                  tierName: t.tierName,
                  description: t.description,
                  price: t.price,
                  deliveryDays: t.deliveryDays,
                  features: t.features?.length ? t.features : [""],
                }))
              : createDefaultOffering({ forMentor }).pricingTiers,
        });
      }
    } catch {
      /* keep defaults */
    } finally {
      setLoading(false);
    }
  }, [canManagePricing, forMentor]);

  useEffect(() => {
    loadServices();
  }, [loadServices]);

  const persist = async (savedAsDraft) => {
    setMessage("");
    setSaving(true);
    try {
      const result = await createOrUpdateService({ ...offering, savedAsDraft });
      if (result?.offering) {
        setOffering((prev) => ({
          ...prev,
          savedAsDraft: result.offering.savedAsDraft,
        }));
      }
      await loadServices();

      const legacyItems = (offering.pricingTiers ?? []).map((t) => ({
        title: `${offering.title} — ${t.tierName}`,
        description: t.description || offering.description,
        price: t.price,
        unit: offering.priceUnit,
      }));
      if (legacyItems.length) {
        await savePricing(legacyItems, { alert: false }).catch(() => {});
      }

      const msg = getApiSuccessMessage(
        result,
        savedAsDraft ? "Draft saved." : "Service published successfully."
      );
      showApiAlert(result, msg);
      setMessage(msg);
    } catch (err) {
      setMessage(getApiErrorMessage(err, "Unable to save service offering."));
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <PageHeader
        title="Service Pricing"
        icon="💰"
        subtitle="Build 2–4 tier packages, save drafts, or publish to your gig profile."
      />
      <div className="max-w-5xl rounded-xl bg-white p-8 shadow-md">
        {!canManagePricing ? (
          <p className="text-sm text-slate-600">
            Service pricing is only for Mentors, Vendors, Marketing, and Couriers. Entrepreneurs browse and buy services — they do not create offerings.
          </p>
        ) : offering.savedAsDraft ? (
          <span className="mb-4 inline-flex rounded-full border border-amber-200 bg-amber-50 px-3 py-1 text-xs font-bold uppercase tracking-wide text-amber-900">
            Draft
          </span>
        ) : null}
        {canManagePricing && (loading || profileLoading) ? (
          <p className="text-slate-500">Loading pricing…</p>
        ) : canManagePricing ? (
          <>
            <PricingEditor
              offering={offering}
              onChange={setOffering}
              onSaveDraft={() => persist(true)}
              onPublish={() => persist(false)}
              saving={saving}
              draftOfferings={draftOfferings}
            />
            {offering?.id && offering?.isActive !== false && (
              <button
                type="button"
                className="mt-4 rounded-xl border border-rose-200 px-4 py-2 text-sm font-semibold text-rose-700 hover:bg-rose-50"
                onClick={async () => {
                  try {
                    await archiveService(offering.id);
                    setMessage("Offering archived.");
                    const items = await fetchMyServices();
                    setDraftOfferings(items);
                    if (items[0]) setOffering(items[0]);
                  } catch (err) {
                    setMessage(getApiErrorMessage(err, "Unable to archive offering."));
                  }
                }}
              >
                Archive this package
              </button>
            )}
            {message && (
              <p
                className={`mt-4 text-sm ${
                  message.includes("success") || message.includes("Draft") || message.includes("published")
                    ? "text-green-600"
                    : "text-red-600"
                }`}
              >
                {message}
              </p>
            )}
          </>
        ) : null}
      </div>
    </>
  );
}
