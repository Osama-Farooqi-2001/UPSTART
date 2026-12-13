import React from "react";
import SaaSHeroSection from "../../../src/components/ui/SaaSHeroSection";

export default function MarketplaceHero({ count }) {
  return (
    <SaaSHeroSection
      badge="Verified micro-vendor ecosystem"
      title="Source from Karachi's local"
      highlight="wholesale hubs"
      description="Bypass massive corporate mills. Connect with small-scale workshops, Jodia Bazar suppliers, and SITE stitching units with realistic low MOQs for your startup."
      stats={[
        { value: count != null ? String(count) : "—", label: "Verified hubs" },
        { value: "12 Pcs", label: "Lowest MOQ" },
        { value: "100%", label: "Karachi sourced" },
      ]}
    />
  );
}
