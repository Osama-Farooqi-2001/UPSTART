import React, { useState, useEffect } from "react";
import { useNavigate } from "react-router-dom";
import PageHeader from "../../components/common/PageHeader";
import { goBack } from "../../../src/utils/browserBack";
import BookmarkButton from "../../components/bookmarks/BookmarkButton";
import ConnectButton from "../../components/connections/ConnectButton";
import MentorBookingModal from "../../components/bookings/MentorBookingModal";
import RequestQuoteModal from "../../components/inquiries/RequestQuoteModal";
import { fetchProviderDetail, fetchProviderListings } from "../../../src/api/providersApi";
import { normalizeRole, ROLES } from "../../constants/roles";
import UserAvatar from "../../../src/components/ui/UserAvatar";
import VerifiedBadge from "../../../src/components/ui/VerifiedBadge";

export default function PublicProfileView({ userId, currentUserRole, navigateToView }) {
  const navigate = useNavigate();
  const [profile, setProfile] = useState(null);
  const [loading, setLoading] = useState(true);
  const [bookingOpen, setBookingOpen] = useState(false);
  const [quoteOpen, setQuoteOpen] = useState(false);

  useEffect(() => {
    if (!userId)
    {
      return;
    }
    setLoading(true);
    fetchProviderDetail(userId)
      .then(async (detail) => {
        if (!detail) {
          setProfile(null);
          return;
        }
        const listings = detail.listings?.length
          ? detail.listings
          : await fetchProviderListings(userId).catch(() => []);
        setProfile({ ...detail, listings, pricing: listings, services: listings });
      })
      .catch(() => setProfile(null))
      .finally(() => setLoading(false));
  }, [userId]);

  const role = normalizeRole(profile?.role);
  const canBook =
    normalizeRole(currentUserRole) === ROLES.ENTREPRENEUR && role === ROLES.MENTOR;
  const canQuote =
    normalizeRole(currentUserRole) === ROLES.ENTREPRENEUR &&
    [ROLES.VENDOR, ROLES.MARKETING, ROLES.COURIER, ROLES.MENTOR].includes(role);

  if (!userId) {
    return (
      <div className="text-center py-12 text-slate-500">Select a provider to view their profile.</div>
    );
  }

  if (loading)
  {
    return <div className="text-center py-12 text-slate-500">Loading profile...</div>;
  }
  if (!profile)
  {
    return <div className="text-center py-12 text-slate-500">Profile not found.</div>;
  }

  const pricing = profile.pricing ?? profile.services ?? profile.listings ?? [];

  return (
    <>
      <PageHeader
        title={profile.displayName ?? profile.username ?? "Provider Profile"}
        icon="💼"
        subtitle={profile.tagline ?? profile.headline ?? profile.domain ?? role}
      />
      <div className="bg-white rounded-2xl shadow-md overflow-hidden max-w-4xl">
        <div className="h-32 bg-gradient-to-r from-indigo-600 to-blue-500" />
        <div className="px-8 pb-8 -mt-12 flex flex-wrap items-end justify-between gap-4">
          <div>
            <UserAvatar user={profile} role={role} size="xl" />
            <div className="flex flex-wrap items-center gap-2 mt-3">
              <h2 className="text-2xl font-bold text-slate-900">
                {profile.displayName ?? profile.username}
              </h2>
              <VerifiedBadge user={profile} showLabel />
            </div>
            <p className="text-sm text-slate-500 capitalize">{role}</p>
            {(profile.averageRating ?? profile.rating) != null && (
              <p className="text-amber-600 font-semibold mt-1">
                ★ {Number(profile.averageRating ?? profile.rating).toFixed(1)} rating
              </p>
            )}
          </div>
          <div className="flex flex-wrap gap-2 items-start">
            <ConnectButton provider={profile} currentUserRole={currentUserRole} />
            <BookmarkButton provider={profile} />
            {canBook && (
              <button
                type="button"
                onClick={() => setBookingOpen(true)}
                className="px-4 py-2 rounded-xl bg-indigo-600 text-white font-semibold hover:bg-indigo-500"
              >
                Book 1-on-1
              </button>
            )}
            {canQuote && (
              <button
                type="button"
                onClick={() => setQuoteOpen(true)}
                className="px-4 py-2 rounded-xl border border-indigo-200 text-indigo-700 font-semibold hover:bg-indigo-50"
              >
                Request quote
              </button>
            )}
          </div>
        </div>

        <div className="px-8 pb-8 space-y-6">
          {profile.bio && (
            <section>
              <h3 className="font-semibold text-slate-900 mb-2">About</h3>
              <p className="text-slate-600 leading-relaxed">{profile.bio}</p>
            </section>
          )}

          {role === ROLES.MENTOR && profile.expertiseAreas && (
            <section>
              <h3 className="font-semibold text-slate-900 mb-2">Expertise</h3>
              <p className="text-slate-600">{profile.expertiseAreas}</p>
            </section>
          )}

          {role === ROLES.VENDOR && profile.productTypes && (
            <section>
              <h3 className="font-semibold text-slate-900 mb-2">Products</h3>
              <p className="text-slate-600">{profile.productTypes}</p>
            </section>
          )}

          {role === ROLES.COURIER && profile.coverageCities && (
            <section>
              <h3 className="font-semibold text-slate-900 mb-2">Coverage</h3>
              <p className="text-slate-600">{profile.coverageCities}</p>
            </section>
          )}

          {pricing.length > 0 && (
            <section>
              <h3 className="font-semibold text-slate-900 mb-3">Services & Listings</h3>
              <div className="grid gap-3 sm:grid-cols-2">
                {pricing.map((item, idx) => (
                  <div key={item.id ?? idx} className="rounded-xl border border-slate-200 p-4">
                    <p className="font-semibold text-slate-900">{item.title}</p>
                    {item.description && <p className="text-sm text-slate-600 mt-1">{item.description}</p>}
                    <p className="text-blue-700 font-bold mt-2">
                      PKR {Number(item.price).toLocaleString()}
                      {item.unit ? ` / ${item.unit}` : item.priceUnit ? ` / ${item.priceUnit}` : ""}
                    </p>
                    {(item.pricingTiers ?? []).length > 0 && (
                      <ul className="mt-3 space-y-2">
                        {item.pricingTiers.map((tier, tIdx) => (
                          <li key={`${tier.tierName}-${tIdx}`} className="text-sm text-slate-700 border-t border-slate-100 pt-2">
                            <div className="flex justify-between gap-2">
                              <span className="font-medium">{tier.tierName || "Tier"}</span>
                              <span className="text-blue-700 font-semibold">
                                PKR {Number(tier.price || 0).toLocaleString()}
                                {tier.deliveryDays ? ` · ${tier.deliveryDays}d` : ""}
                              </span>
                            </div>
                            {(tier.features ?? []).length > 0 && (
                              <p className="text-xs text-slate-500 mt-1">{tier.features.join(" · ")}</p>
                            )}
                          </li>
                        ))}
                      </ul>
                    )}
                  </div>
                ))}
              </div>
            </section>
          )}

          <button
            type="button"
            onClick={() => goBack(navigate)}
            className="text-sm text-blue-600 hover:underline"
          >
            ← Back
          </button>
        </div>
      </div>

      {bookingOpen && (
        <MentorBookingModal
          mentor={profile}
          onClose={() => setBookingOpen(false)}
          navigateToView={navigateToView}
        />
      )}
      <RequestQuoteModal
        open={quoteOpen}
        onClose={() => setQuoteOpen(false)}
        provider={profile}
      />
    </>
  );
}

