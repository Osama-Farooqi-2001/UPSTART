import React, { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import MarketplaceHero from "../LandingPageMarketplace/MarketplaceHero";
import MarketplaceGrid from "../LandingPageMarketplace/MarketplaceGrid";
import JoinVendorSection from "../LandingPageMarketplace/JoinVendorSection";
import ProductCatalog from "../../../src/components/marketplace/ProductCatalog";
import { browseProviders } from "../../../src/api/providersApi";
import { mapProviderToMarketplaceCard } from "../../../src/api/apiUtils";
import { addOrUpdateCartItem } from "../../../src/api/cartApi";

export default function Marketplace() {
  const navigate = useNavigate();
  const [vendors, setVendors] = useState([]);
  const [vendorsLoading, setVendorsLoading] = useState(true);
  const [vendorsError, setVendorsError] = useState("");

  useEffect(() => {
    browseProviders({ role: "vendor" })
      .then((providers) => {
        setVendors(providers.map(mapProviderToMarketplaceCard));
        setVendorsError("");
      })
      .catch((err) => {
        console.error("Marketplace browse failed:", err);
        setVendorsError("Unable to load marketplace vendors right now.");
        setVendors([]);
      })
      .finally(() => setVendorsLoading(false));
  }, []);

  // Guests browse freely; adding to the cart requires an account.
  const handleAddToCart = useCallback(
    async (item, quantity) => {
      if (!localStorage.getItem("token")) {
        navigate("/login");
        return;
      }
      await addOrUpdateCartItem(item.id, quantity, { increment: true });
    },
    [navigate]
  );

  const signedIn = Boolean(localStorage.getItem("token"));

  return (
    <main className="w-full bg-slate-50 min-h-screen py-8 md:py-12 px-4 sm:px-6 md:px-8">
      <div className="max-w-7xl mx-auto">
        <MarketplaceHero count={vendorsLoading ? null : vendors.length} />

        <div className="mt-8">
          <h2 className="mb-1 text-xl font-bold text-blue-950">Products from our vendors</h2>
          <p className="mb-5 text-sm text-slate-500">
            Live listings from every verified vendor. Best sellers appear first.
            {!signedIn && " Sign in to add items to your cart."}
          </p>
          <ProductCatalog
            onAddToCart={handleAddToCart}
            onViewCart={() => navigate("/dashboard?view=cart")}
            footerNote={signedIn ? "" : "You will be asked to sign in before checkout."}
            emptyMessage="No vendor products are listed yet. Check back soon."
          />
        </div>

        <div className="mt-14">
          <h2 className="mb-1 text-xl font-bold text-blue-950">Verified vendors</h2>
          <p className="mb-2 text-sm text-slate-500">
            Prefer to talk to a supplier directly? Browse our verified vendor directory.
          </p>
          {vendorsLoading ? (
            <p className="text-center text-slate-500 py-12">Loading verified vendors...</p>
          ) : vendorsError ? (
            <p className="text-center text-amber-700 py-12">{vendorsError}</p>
          ) : vendors.length === 0 ? (
            <p className="text-center text-slate-500 py-12">
              No verified vendors yet. Check back after providers complete verification.
            </p>
          ) : (
            <MarketplaceGrid items={vendors} />
          )}
        </div>

        <JoinVendorSection />
      </div>
    </main>
  );
}
