import React from "react";
import { Bookmark } from "lucide-react";
import { useBookmarksContext } from "../../context/BookmarksContext";

export default function BookmarkButton({ provider, className = "" }) {
  const { isBookmarked, toggleBookmark } = useBookmarksContext();
  const userId = provider?.id ?? provider?.userId;
  const saved = isBookmarked(userId);

  const handleClick = async (e) => {
    e.stopPropagation();
    await toggleBookmark(provider);
  };

  return (
    <button
      type="button"
      onClick={handleClick}
      title={saved ? "Remove from favorites" : "Save to favorites"}
      className={`inline-flex items-center justify-center w-9 h-9 rounded-full border transition ${
        saved
          ? "bg-amber-50 border-amber-300 text-amber-600"
          : "bg-white border-slate-200 text-slate-400 hover:text-amber-500 hover:border-amber-300"
      } ${className}`}
    >
      <Bookmark
        size={16}
        strokeWidth={2}
        className={saved ? "fill-amber-500/30" : ""}
        aria-hidden="true"
      />
    </button>
  );
}
