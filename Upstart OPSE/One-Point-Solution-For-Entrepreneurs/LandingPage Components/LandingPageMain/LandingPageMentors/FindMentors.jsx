import React, { useEffect, useState } from "react";
import MentorsHero from "../LandingPageMentors/MentorsHero";
import MentorsGrid from "../LandingPageMentors/MentorsGrid";
import JoinMentorSection from "../LandingPageMentors/JoinMentorSection";
import { browseProviders } from "../../../src/api/providersApi";
import { mapProviderToMentorCard } from "../../../src/api/apiUtils";
import { FALLBACK_MENTORS } from "../../../Constants/landingFallback";

export default function FindMentors() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    browseProviders({ role: "mentor" })
      .then((providers) => {
        const cards = providers.map(mapProviderToMentorCard);
        setItems(cards.length > 0 ? cards : FALLBACK_MENTORS);
        if (cards.length === 0)
        {
          setError("");
        }
      })
      .catch((err) => {
        console.error("Mentors browse failed:", err);
        setError("");
        setItems(FALLBACK_MENTORS);
      })
      .finally(() => setLoading(false));
  }, []);

  return (
    <main className="w-full bg-slate-50 min-h-screen py-8 md:py-12 px-4 sm:px-6 md:px-8">
      <div className="max-w-7xl mx-auto">
        <MentorsHero count={items.length} />
        {loading ? (
          <p className="text-center text-slate-500 py-12">Loading verified mentors...</p>
        ) : error ? (
          <p className="text-center text-amber-700 py-12">{error}</p>
        ) : items.length === 0 ? (
          <p className="text-center text-slate-500 py-12">
            No verified mentors yet. Mentors appear after profile verification.
          </p>
        ) : (
          <MentorsGrid items={items} />
        )}
        <JoinMentorSection />
      </div>
    </main>
  );
}
