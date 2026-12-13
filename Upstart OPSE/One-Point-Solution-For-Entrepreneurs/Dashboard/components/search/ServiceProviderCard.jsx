import React from "react";
import BookmarkButton from "../bookmarks/BookmarkButton";
import ConnectButton from "../connections/ConnectButton";
import { normalizeRole } from "../../constants/roles";
import UserAvatar from "../../../src/components/ui/UserAvatar";
import VerifiedBadge from "../../../src/components/ui/VerifiedBadge";
import { isUserVerified } from "../../../src/utils/profileUtils";



function StarRating({ rating = 0 }) {

  const value = Number(rating) || 0;

  return (

    <span className="inline-flex items-center gap-1 text-amber-500 text-sm font-semibold">

      <span>★</span>

      <span className="text-slate-700">{value > 0 ? value.toFixed(1) : "New"}</span>

    </span>

  );

}



export default function ServiceProviderCard({ provider, onOpen, currentUserRole }) {

  const name = provider.displayName ?? provider.username ?? provider.name ?? "Provider";

  const role = normalizeRole(provider.role ?? provider.targetType ?? "provider");

  const category = provider.category ?? provider.domain ?? provider.primaryCategory ?? "General";

  const price = provider.minPrice ?? provider.startingPrice ?? provider.hourlyRate ?? provider.price;

  const verified = isUserVerified(provider);

  const headline = provider.tagline ?? provider.headline ?? provider.bio;



  return (

    <article

      role="button"

      tabIndex={0}

      onClick={() => onOpen?.(provider)}

      onKeyDown={(e) => e.key === "Enter" && onOpen?.(provider)}

      className="group bg-white rounded-2xl border border-slate-200 shadow-sm hover:shadow-lg hover:border-blue-200 transition cursor-pointer overflow-hidden"

    >

      <div className="h-2 bg-gradient-to-r from-blue-500 via-indigo-500 to-violet-500" />

      <div className="p-6">

        <div className="flex items-start justify-between gap-3">

          <div className="flex items-center gap-3 min-w-0">

            <UserAvatar user={provider} name={name} role={role} size="md" />

            <div className="min-w-0">

              <h3 className="font-bold text-slate-900 truncate group-hover:text-blue-700 transition flex items-center gap-1.5">
                <span className="truncate">{name}</span>
                <VerifiedBadge user={provider} size="sm" />
              </h3>

              <p className="text-xs uppercase tracking-wide text-slate-500">{role}</p>

            </div>

          </div>

          <BookmarkButton provider={provider} />

        </div>



        <p className="mt-4 text-sm text-slate-600 line-clamp-2">

          {headline ?? `Professional ${role} services in ${category}.`}

        </p>



        <div className="mt-4 flex flex-wrap items-center gap-3">

          <StarRating rating={provider.averageRating ?? provider.rating} />

          <span className="text-xs px-2.5 py-1 rounded-full bg-slate-100 text-slate-600">{category}</span>

          {verified && <VerifiedBadge user={provider} size="sm" showLabel />}

        </div>



        {price != null && Number(price) > 0 && (

          <p className="mt-4 text-sm font-semibold text-blue-700">

            From PKR {Number(price).toLocaleString()}

            {provider.priceUnit ? ` / ${provider.priceUnit}` : role === "mentor" ? " / session" : ""}

          </p>

        )}

        {(() => {
          const tiers = (provider.services ?? provider.listings ?? [])
            .flatMap((s) => s.pricingTiers ?? [])
            .slice(0, 3);
          if (!tiers.length) return null;
          return (
            <div className="mt-3 flex flex-wrap gap-1.5">
              {tiers.map((t, i) => (
                <span
                  key={`${t.tierName}-${i}`}
                  className="text-[11px] px-2 py-0.5 rounded-full bg-indigo-50 text-indigo-700 border border-indigo-100"
                >
                  {t.tierName || "Tier"} · {Number(t.price || 0).toLocaleString()}
                  {t.deliveryDays ? ` · ${t.deliveryDays}d` : ""}
                </span>
              ))}
            </div>
          );
        })()}



        <div className="mt-5 flex gap-2">
          <ConnectButton
            provider={provider}
            currentUserRole={currentUserRole ?? localStorage.getItem("role")}
            className="flex-1"
          />
          <button
            type="button"
            onClick={(e) => {
              e.stopPropagation();
              onOpen?.(provider);
            }}
            className="flex-1 py-2.5 rounded-xl bg-blue-600 text-white text-sm font-semibold hover:bg-blue-500 transition"
          >
            View Profile
          </button>
        </div>

      </div>

    </article>

  );

}


