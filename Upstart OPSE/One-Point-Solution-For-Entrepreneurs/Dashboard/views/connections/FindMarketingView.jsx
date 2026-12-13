import React from "react";
import PageHeader from "../../components/common/PageHeader";
import ServiceSearchPanel from "../../components/search/ServiceSearchPanel";
import { VIEW_KEYS } from "../../constants/views";

export default function FindMarketingView({ onOpenProfile }) {
  return (
    <>
      <PageHeader title="Find Marketing Services" icon="📣" subtitle="Browse marketing professionals and campaign packages." />
      <ServiceSearchPanel
        defaultType="marketing"
        title="Marketing"
        onOpenProfile={(provider) =>
          onOpenProfile?.(VIEW_KEYS.PUBLIC_PROFILE, {
            userId: provider.id ?? provider.userId,
          })
        }
        categories={["Branding", "Social Media", "SEO", "Content", "Ads"]}
      />
    </>
  );
}
