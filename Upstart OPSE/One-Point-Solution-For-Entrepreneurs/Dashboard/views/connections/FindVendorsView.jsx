import React from "react";
import PageHeader from "../../components/common/PageHeader";
import ServiceSearchPanel from "../../components/search/ServiceSearchPanel";
import { VIEW_KEYS } from "../../constants/views";

export default function FindVendorsView({ onOpenProfile }) {
  return (
    <>
      <PageHeader title="Find Vendors" icon="🏪" subtitle="Search verified vendors by name, domain, or category." />
      <ServiceSearchPanel
        defaultType="vendor"
        title="Vendors"
        onOpenProfile={(provider) =>
          onOpenProfile?.(VIEW_KEYS.PUBLIC_PROFILE, {
            userId: provider.id ?? provider.userId,
          })
        }
        categories={["Retail", "Technology", "Wholesale", "Food", "Manufacturing"]}
      />
    </>
  );
}
