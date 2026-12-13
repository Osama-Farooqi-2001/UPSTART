import React from "react";

const MIN_TIERS = 2;
const MAX_TIERS = 4;

function emptyTier(index) {
  return {
    id: `tier-${index}-${Date.now()}`,
    tierName: index === 0 ? "Basic" : index === 1 ? "Standard" : `Tier ${index + 1}`,
    description: "",
    price: "",
    deliveryDays: "",
    features: [""],
  };
}

export function createDefaultOffering({ forMentor = false } = {}) {
  return {
    title: forMentor ? "1-on-1 mentoring session" : "",
    description: forMentor
      ? "45-minute mentoring session (Pakistan time slots)."
      : "",
    category: forMentor ? "Mentoring" : "",
    domain: "",
    basePrice: "",
    priceUnit: forMentor ? "session" : "project",
    savedAsDraft: true,
    pricingTiers: [emptyTier(0), emptyTier(1)],
  };
}

export default function PricingEditor({
  offering,
  onChange,
  onSaveDraft,
  onPublish,
  saving,
  draftOfferings = [],
}) {
  const tiers = offering?.pricingTiers ?? [];

  const patchOffering = (patch) => onChange({ ...offering, ...patch });

  const patchTier = (index, patch) => {
    const next = tiers.map((t, i) => (i === index ? { ...t, ...patch } : t));
    patchOffering({ pricingTiers: next });
  };

  const addTier = () => {
    if (tiers.length >= MAX_TIERS)
    {
      return;
    }
    patchOffering({ pricingTiers: [...tiers, emptyTier(tiers.length)] });
  };

  const removeTier = (index) => {
    if (tiers.length <= MIN_TIERS)
    {
      return;
    }
    patchOffering({ pricingTiers: tiers.filter((_, i) => i !== index) });
  };

  const addFeature = (tierIndex) => {
    const tier = tiers[tierIndex];
    patchTier(tierIndex, { features: [...(tier.features ?? []), ""] });
  };

  const updateFeature = (tierIndex, featureIndex, value) => {
    const tier = tiers[tierIndex];
    const features = (tier.features ?? []).map((f, i) => (i === featureIndex ? value : f));
    patchTier(tierIndex, { features });
  };

  const removeFeature = (tierIndex, featureIndex) => {
    const tier = tiers[tierIndex];
    const features = (tier.features ?? []).filter((_, i) => i !== featureIndex);
    patchTier(tierIndex, { features: features.length ? features : [""] });
  };

  return (
    <div className="space-y-6">
      {draftOfferings.length > 0 && (
        <div className="flex flex-wrap gap-2">
          {draftOfferings.map((d) => (
            <span
              key={d.id ?? d.title}
              className="inline-flex items-center gap-1 rounded-full border border-amber-200 bg-amber-50 px-3 py-1 text-xs font-semibold text-amber-900"
            >
              Draft
              <span className="font-normal text-amber-800">{d.title || "Untitled service"}</span>
            </span>
          ))}
        </div>
      )}

      <div className="grid gap-4 md:grid-cols-2">
        <label className="block">
          <span className="text-sm font-medium text-slate-700">Service title</span>
          <input
            type="text"
            value={offering.title ?? ""}
            onChange={(e) => patchOffering({ title: e.target.value })}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
            placeholder="e.g. Brand identity package"
          />
        </label>
        <label className="block">
          <span className="text-sm font-medium text-slate-700">Category</span>
          <input
            type="text"
            value={offering.category ?? ""}
            onChange={(e) => patchOffering({ category: e.target.value })}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
            placeholder="Design, Legal, Logistics…"
          />
        </label>
        <label className="block md:col-span-2">
          <span className="text-sm font-medium text-slate-700">Description</span>
          <textarea
            rows={3}
            value={offering.description ?? ""}
            onChange={(e) => patchOffering({ description: e.target.value })}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
            placeholder="What clients receive at each tier…"
          />
        </label>
        <label className="block">
          <span className="text-sm font-medium text-slate-700">Starting price (PKR)</span>
          <input
            type="number"
            min="0"
            value={offering.basePrice ?? ""}
            onChange={(e) => patchOffering({ basePrice: e.target.value })}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
          />
        </label>
        <label className="block">
          <span className="text-sm font-medium text-slate-700">Price unit</span>
          <select
            value={offering.priceUnit ?? "project"}
            onChange={(e) => patchOffering({ priceUnit: e.target.value })}
            className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2"
          >
            <option value="project">Per project</option>
            <option value="hour">Per hour</option>
            <option value="day">Per day</option>
            <option value="delivery">Per delivery</option>
            <option value="campaign">Per campaign</option>
          </select>
        </label>
      </div>

      <div>
        <div className="mb-3 flex items-center justify-between gap-3">
          <h3 className="text-sm font-semibold text-slate-800">
            Pricing tiers ({MIN_TIERS}–{MAX_TIERS})
          </h3>
          <button
            type="button"
            onClick={addTier}
            disabled={tiers.length >= MAX_TIERS}
            className="rounded-xl border border-blue-300 px-3 py-1.5 text-sm font-semibold text-blue-700 hover:bg-blue-50 disabled:opacity-50"
          >
            + Add tier
          </button>
        </div>

        <div className="grid gap-4 lg:grid-cols-2">
          {tiers.map((tier, index) => (
            <div
              key={tier.id ?? index}
              className="rounded-xl border border-slate-200 bg-slate-50 p-4 shadow-sm"
            >
              <div className="mb-3 flex items-start justify-between gap-2">
                <input
                  type="text"
                  value={tier.tierName ?? ""}
                  onChange={(e) => patchTier(index, { tierName: e.target.value })}
                  placeholder="Tier name"
                  className="flex-1 rounded-lg border border-slate-300 px-3 py-2 font-semibold text-slate-900"
                />
                {tiers.length > MIN_TIERS && (
                  <button
                    type="button"
                    onClick={() => removeTier(index)}
                    className="text-xs font-semibold text-red-600 hover:text-red-700"
                  >
                    Remove
                  </button>
                )}
              </div>
              <textarea
                rows={2}
                value={tier.description ?? ""}
                onChange={(e) => patchTier(index, { description: e.target.value })}
                placeholder="Short tier description"
                className="mb-3 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
              />
              <div className="mb-3 grid grid-cols-2 gap-2">
                <input
                  type="number"
                  min="0"
                  value={tier.price ?? ""}
                  onChange={(e) => patchTier(index, { price: e.target.value })}
                  placeholder="Price (PKR)"
                  className="rounded-lg border border-slate-300 px-3 py-2 text-sm"
                />
                <input
                  type="number"
                  min="0"
                  value={tier.deliveryDays ?? ""}
                  onChange={(e) => patchTier(index, { deliveryDays: e.target.value })}
                  placeholder="Delivery days"
                  className="rounded-lg border border-slate-300 px-3 py-2 text-sm"
                />
              </div>
              <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-500">
                Features
              </p>
              <ul className="space-y-2">
                {(tier.features ?? [""]).map((feature, fi) => (
                  <li key={fi} className="flex gap-2">
                    <input
                      type="text"
                      value={feature}
                      onChange={(e) => updateFeature(index, fi, e.target.value)}
                      placeholder="Feature included in this tier"
                      className="flex-1 rounded-lg border border-slate-300 px-2 py-1.5 text-sm"
                    />
                    <button
                      type="button"
                      onClick={() => removeFeature(index, fi)}
                      className="text-xs text-slate-500 hover:text-red-600"
                    >
                      ×
                    </button>
                  </li>
                ))}
              </ul>
              <button
                type="button"
                onClick={() => addFeature(index)}
                className="mt-2 text-xs font-semibold text-blue-600 hover:underline"
              >
                + Add feature
              </button>
            </div>
          ))}
        </div>
      </div>

      <div className="flex flex-wrap gap-3 border-t border-slate-200 pt-4">
        <button
          type="button"
          onClick={onSaveDraft}
          disabled={saving}
          className="rounded-xl border-2 border-slate-300 bg-white px-5 py-2.5 font-semibold text-slate-800 hover:bg-slate-50 disabled:opacity-60"
        >
          {saving ? "Saving…" : "Save as Draft"}
        </button>
        <button
          type="button"
          onClick={onPublish}
          disabled={saving}
          className="rounded-xl bg-blue-600 px-5 py-2.5 font-semibold text-white hover:bg-blue-500 disabled:bg-slate-400"
        >
          {saving ? "Publishing…" : "Publish"}
        </button>
      </div>
    </div>
  );
}
