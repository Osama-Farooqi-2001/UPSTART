import React, { useState } from "react";

import PageHeader from "../../components/common/PageHeader";

import ServiceProviderCard from "../../components/search/ServiceProviderCard";

import { useBookmarksContext } from "../../context/BookmarksContext";

import { VIEW_KEYS } from "../../constants/views";

import { normalizeRole } from "../../constants/roles";



const TYPE_FILTERS = [

  { value: "all", label: "All" },

  { value: "vendor", label: "Vendors" },

  { value: "mentor", label: "Mentors" },

  { value: "marketing", label: "Marketing" },

  { value: "courier", label: "Couriers" },

];



export default function FavoritesView({ onOpenProfile }) {

  const { bookmarks, loading, removeBookmark } = useBookmarksContext();

  const [typeFilter, setTypeFilter] = useState("all");



  const filtered = bookmarks.filter((b) =>

    typeFilter === "all"

      ? true

      : normalizeRole(b.targetType ?? b.role) === typeFilter

  );



  const openBookmark = (bookmark) => {

    onOpenProfile?.(VIEW_KEYS.PUBLIC_PROFILE, {

      userId: bookmark.targetUserId ?? bookmark.userId,

    });

  };



  return (

    <>

      <PageHeader title="Favorites" icon="🔖" subtitle="Your saved vendors, mentors, marketing, and courier providers." />

      <div className="flex flex-wrap gap-2 mb-6">

        {TYPE_FILTERS.map((f) => (

          <button

            key={f.value}

            type="button"

            onClick={() => setTypeFilter(f.value)}

            className={`px-3 py-1.5 rounded-full text-sm font-medium ${

              typeFilter === f.value ? "bg-blue-600 text-white" : "bg-white border border-slate-200 text-slate-600"

            }`}

          >

            {f.label}

          </button>

        ))}

      </div>



      {loading ? (

        <div className="text-center py-12 text-slate-500">Loading favorites...</div>

      ) : filtered.length === 0 ? (

        <div className="bg-white rounded-2xl border border-dashed border-slate-300 p-10 text-center text-slate-500">

          No favorites yet. Search providers and tap the bookmark icon to save them here.

        </div>

      ) : (

        <div className="grid gap-6 sm:grid-cols-2 xl:grid-cols-3">

          {filtered.map((bookmark) => (

            <div key={bookmark.id ?? bookmark.bookmarkId} className="relative">

              <ServiceProviderCard

                provider={{

                  id: bookmark.targetUserId ?? bookmark.userId,

                  userId: bookmark.targetUserId ?? bookmark.userId,

                  displayName: bookmark.displayName,

                  role: bookmark.targetType ?? bookmark.role,

                  category: bookmark.category,

                  tagline: bookmark.tagline,

                  averageRating: bookmark.averageRating,

                  minPrice: bookmark.minPrice,

                  isVerified: bookmark.isVerified,
                  profileImageUrl: bookmark.profileImageUrl,

                }}

                onOpen={() => openBookmark(bookmark)}

              />

              <button

                type="button"

                onClick={() => removeBookmark(bookmark.id ?? bookmark.targetUserId)}

                className="absolute top-4 right-16 text-xs text-red-500 hover:underline bg-white/90 px-2 py-1 rounded"

              >

                Remove

              </button>

            </div>

          ))}

        </div>

      )}

    </>

  );

}


