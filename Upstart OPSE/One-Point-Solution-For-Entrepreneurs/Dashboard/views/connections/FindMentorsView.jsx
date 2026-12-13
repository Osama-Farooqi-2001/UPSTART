import React from "react";
import PageHeader from "../../components/common/PageHeader";
import ServiceSearchPanel from "../../components/search/ServiceSearchPanel";
import { VIEW_KEYS } from "../../constants/views";

export default function FindMentorsView({ onOpenProfile }) {
  return (
    <>
      <PageHeader title="Find Mentors" icon="🎓" subtitle="Discover mentors and book 1-on-1 guidance sessions." />
      <ServiceSearchPanel
        defaultType="mentor"
        title="Mentors"
        onOpenProfile={(provider) =>
          onOpenProfile?.(VIEW_KEYS.PUBLIC_PROFILE, {
            userId: provider.id ?? provider.userId,
          })
        }
        categories={["Business", "Finance", "Technology", "Marketing", "Legal"]}
      />
    </>
  );
}
