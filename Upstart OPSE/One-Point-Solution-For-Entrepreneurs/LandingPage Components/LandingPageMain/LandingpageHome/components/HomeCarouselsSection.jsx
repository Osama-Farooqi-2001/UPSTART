import React, { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import MentorsGrid from "../../LandingPageMentors/MentorsGrid";
import MarketplaceGrid from "../../LandingPageMarketplace/MarketplaceGrid";
import { browseProviders } from "../../../../src/api/providersApi";
import {
  mapProviderToMentorCard,
  mapProviderToMarketplaceCard,
} from "../../../../src/api/apiUtils";
import { FALLBACK_MENTORS } from "../../../../Constants/landingFallback";

export default function HomeCarouselsSection() {
  const [mentors, setMentors] = useState([]);
  const [vendors, setVendors] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;

    async function load() {
      try {
        const [mentorRows, vendorRows] = await Promise.all([
          browseProviders({ role: "mentor" }),
          browseProviders({ role: "vendor" }),
        ]);

        if (cancelled)
        {
          return;
        }

        const mentorCards = mentorRows.map(mapProviderToMentorCard);
        const vendorCards = vendorRows.map(mapProviderToMarketplaceCard);

        setMentors(mentorCards.length > 0 ? mentorCards : FALLBACK_MENTORS);
        // Live vendor listings only — no predefined marketplace placeholders.
        setVendors(vendorCards);
      } catch (err) {
        console.error("Home carousels load failed:", err);
        if (!cancelled) {
          setMentors(FALLBACK_MENTORS);
          setVendors([]);
        }
      } finally {
        if (!cancelled)
        {
          setLoading(false);
        }
      }
    }

    load();
    return () => {
      cancelled = true;
    };
  }, []);

  if (loading) {
    return (
      <section className="bg-white py-16 px-6 border-t border-gray-200">
        <p className="text-center text-slate-500 text-sm">Loading mentors and vendors...</p>
      </section>
    );
  }

  return (
    <section className="bg-white border-t border-gray-200">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 md:px-8 py-14">
        <div className="flex flex-col sm:flex-row sm:items-end sm:justify-between gap-4 mb-6">
          <div>
            <h2 className="text-2xl md:text-3xl font-bold text-blue-950">Expert Mentors</h2>
            <p className="text-slate-500 text-sm mt-1">
              Book sessions with verified advisors on Upstart.
            </p>
          </div>
          <Link
            to="/mentors"
            className="text-sm font-semibold text-blue-600 hover:text-blue-800 shrink-0"
          >
            View all mentors →
          </Link>
        </div>
        <MentorsGrid items={mentors} />
      </div>

      <div className="max-w-7xl mx-auto px-4 sm:px-6 md:px-8 py-14 border-t border-gray-100">
        <div className="flex flex-col sm:flex-row sm:items-end sm:justify-between gap-4 mb-6">
          <div>
            <h2 className="text-2xl md:text-3xl font-bold text-blue-950">Verified Vendors</h2>
            <p className="text-slate-500 text-sm mt-1">
              Source packaging, materials, and inventory from the marketplace.
            </p>
          </div>
          <Link
            to="/marketplace"
            className="text-sm font-semibold text-blue-600 hover:text-blue-800 shrink-0"
          >
            Explore marketplace →
          </Link>
        </div>
        <MarketplaceGrid items={vendors} />
      </div>
    </section>
  );
}
