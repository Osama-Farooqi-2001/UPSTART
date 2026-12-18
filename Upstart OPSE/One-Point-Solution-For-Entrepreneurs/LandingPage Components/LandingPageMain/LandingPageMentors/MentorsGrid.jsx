import React, { useState } from "react";
import Slider from "react-slick";
import { useNavigate, useLocation } from "react-router-dom";
import { navigateToAuth } from "../../../src/utils/authReturn";
import VerifiedBadge from "../../../src/components/ui/VerifiedBadge";
import { isUserVerified } from "../../../src/utils/profileUtils";

import "slick-carousel/slick/slick.css";
import "slick-carousel/slick/slick-theme.css";

/** One card on phones/tablets; two only on large desktops. */
function buildSliderSettings(itemCount) {
  const desktopSlides = Math.min(2, Math.max(1, itemCount));
  return {
    dots: itemCount > 1,
    infinite: itemCount > 1,
    speed: 700,
    slidesToShow: desktopSlides,
    slidesToScroll: 1,
    autoplay: itemCount > 1,
    autoplaySpeed: 3000,
    arrows: false,
    centerMode: false,
    responsive: [
      {
        breakpoint: 1024,
        settings: {
          slidesToShow: 1,
          slidesToScroll: 1,
          infinite: itemCount > 1,
          dots: itemCount > 1,
        },
      },
    ],
  };
}

export default function MentorsGrid({ items = [] }) {
  const [selectedCategory, setSelectedCategory] = useState("All");
  const navigate = useNavigate();
  const location = useLocation();

  if (!items.length) {
    return null;
  }

  const categories = [
    "All",
    ...new Set(items.map((i) => i.specialty).filter(Boolean)),
  ];

  const filteredMentors =
    selectedCategory === "All"
      ? items
      : items.filter((mentor) => mentor.specialty === selectedCategory);

  const sliderSettings = buildSliderSettings(filteredMentors.length);

  const handleBookSession = () => {
    navigateToAuth(navigate, "/login", location.pathname);
  };

  return (
    <div className="w-full mt-6">
      <div className="w-full border-b border-gray-200 pb-4 mb-8">
        <div className="flex items-center gap-2 overflow-x-auto no-scrollbar pb-2 pt-1 -mx-2 px-2">
          <span className="text-[11px] font-bold text-gray-400 uppercase tracking-wider shrink-0 mr-1 hidden sm:inline">
            Expertise:
          </span>

          {categories.map((cat) => (
            <button
              key={cat}
              type="button"
              onClick={() => setSelectedCategory(cat)}
              className={`text-xs font-semibold px-4 py-1.5 rounded-full border shrink-0 transition duration-150 focus:outline-none ${
                selectedCategory === cat
                  ? "bg-blue-600 border-blue-600 text-white shadow-sm"
                  : "bg-white border-gray-200 text-gray-600 hover:border-gray-300"
              }`}
            >
              {cat}
            </button>
          ))}
        </div>
      </div>

      <Slider
        key={`mentors-${selectedCategory}-${filteredMentors.length}`}
        {...sliderSettings}
        className="-mx-2 sm:-mx-3"
      >
        {filteredMentors.map((mentor) => (
          <div key={mentor.id} className="px-2 sm:px-3">
            <div className="bg-white border border-gray-200 rounded-2xl p-4 sm:p-6 shadow-sm hover:shadow-md hover:border-gray-300 transition duration-200 flex flex-col justify-between h-full min-h-[260px]">
              <div>
                <div className="flex flex-wrap justify-between items-start gap-2 mb-3">
                  <span className="text-[10px] font-bold uppercase tracking-wider text-blue-600 bg-blue-50/80 px-2.5 py-1 rounded-md border border-blue-100 max-w-full">
                    {mentor.specialty}
                  </span>

                  <span className="text-xs font-mono font-medium text-gray-500 flex items-start gap-1 max-w-full">
                    <span className="shrink-0" aria-hidden="true">
                      📍
                    </span>
                    <span className="break-words text-right">{mentor.location}</span>
                  </span>
                </div>

                <h3 className="text-base sm:text-lg font-bold text-blue-950 tracking-tight flex flex-wrap items-center gap-2">
                  <span className="break-words">{mentor.name}</span>
                  {isUserVerified(mentor) && (
                    <VerifiedBadge user={mentor} size="sm" />
                  )}
                </h3>

                <p className="text-xs text-gray-400 font-medium mb-3 break-words">
                  {mentor.role}
                </p>

                <p className="text-gray-600 text-xs sm:text-sm leading-relaxed mb-4 break-words">
                  {mentor.bio}
                </p>

                <div className="flex flex-wrap gap-1.5 mb-5">
                  {(mentor.tags ?? []).map((tag, idx) => (
                    <span
                      key={idx}
                      className="text-[9px] font-medium text-slate-500 bg-slate-100 px-2 py-0.5 rounded"
                    >
                      #{tag}
                    </span>
                  ))}
                </div>
              </div>

              <div className="pt-4 border-t border-gray-100 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between mt-auto">
                <div className="min-w-0 flex-1">
                  <p className="text-[10px] text-gray-400 uppercase tracking-wider font-semibold">
                    Affiliation
                  </p>
                  <p className="text-xs font-bold text-gray-800 truncate">
                    {mentor.company}
                  </p>
                </div>

                <button
                  type="button"
                  onClick={handleBookSession}
                  className="w-full sm:w-auto bg-blue-600 hover:bg-blue-500 text-white text-xs font-semibold px-4 py-2.5 rounded-lg transition shrink-0 shadow-sm"
                >
                  Book Session
                </button>
              </div>
            </div>
          </div>
        ))}
      </Slider>
    </div>
  );
}
