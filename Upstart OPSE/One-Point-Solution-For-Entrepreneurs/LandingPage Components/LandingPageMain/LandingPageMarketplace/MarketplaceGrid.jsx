import React, { useState } from "react";
import Slider from "react-slick";
import VerifiedBadge from "../../../src/components/ui/VerifiedBadge";
import { isUserVerified } from "../../../src/utils/profileUtils";

import "slick-carousel/slick/slick.css";
import "slick-carousel/slick/slick-theme.css";

function isLowStock(vendor) {
  if (vendor.isLowStock) {
    return true;
  }
  const initial = vendor.initialQuantity ?? 0;
  const current = vendor.currentQuantity ?? 0;
  return initial > 0 && current <= initial * 0.1;
}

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
        // react-slick: applies when window width < breakpoint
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

const imageSliderSettings = {
  dots: true,
  infinite: true,
  speed: 500,
  slidesToShow: 1,
  slidesToScroll: 1,
  arrows: false,
  autoplay: false,
};

export default function MarketplaceGrid({ items = [] }) {
  const [selectedCategory, setSelectedCategory] = useState("All");

  if (!items.length) {
    return null;
  }

  const categories = [
    "All",
    ...new Set(items.map((i) => i.category).filter(Boolean)),
  ];

  const filteredVendors =
    selectedCategory === "All"
      ? items
      : items.filter((vendor) => vendor.category === selectedCategory);

  const sliderSettings = buildSliderSettings(filteredVendors.length);

  return (
    <div className="w-full mt-6">
      <div className="w-full border-b border-gray-200 pb-4 mb-8">
        <div className="flex items-center gap-2 overflow-x-auto no-scrollbar scroll-smooth pb-2 pt-1 -mx-2 px-2">
          <span className="text-[11px] font-bold text-gray-400 uppercase tracking-wider shrink-0 mr-1 hidden sm:inline">
            Sectors:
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
        key={`market-${selectedCategory}-${filteredVendors.length}`}
        {...sliderSettings}
        className="-mx-2 sm:-mx-3"
      >
        {filteredVendors.map((vendor) => {
          const images = (vendor.imageUrls ?? []).filter(Boolean);
          const low = isLowStock(vendor);
          return (
            <div key={vendor.id} className="px-2 sm:px-3">
              <div className="bg-white border border-gray-200 rounded-2xl p-4 sm:p-6 shadow-sm hover:shadow-md hover:border-gray-300 transition duration-200 flex flex-col justify-between h-full min-h-[260px]">
                <div>
                  {images.length > 0 && (
                    <div className="mb-3 overflow-hidden rounded-xl">
                      <Slider {...imageSliderSettings} className="landing-marketplace-images">
                        {images.map((url, idx) => (
                          <div key={idx}>
                            <img
                              src={url}
                              alt=""
                              className="h-32 w-full object-cover"
                            />
                          </div>
                        ))}
                      </Slider>
                    </div>
                  )}

                  <div className="flex flex-wrap justify-between items-start gap-2 mb-3">
                    <span className="text-[10px] font-bold uppercase tracking-wider text-blue-600 bg-blue-50/80 px-2.5 py-1 rounded-md border border-blue-100 max-w-full">
                      {vendor.category}
                    </span>
                    <div className="flex flex-wrap items-center justify-end gap-1">
                      {low && (
                        <span className="text-[10px] font-bold uppercase text-red-700 bg-red-50 border border-red-100 px-2 py-0.5 rounded">
                          Low stock
                        </span>
                      )}
                      <span className="text-xs font-mono font-bold text-gray-900 bg-slate-100 px-2 py-0.5 rounded whitespace-nowrap">
                        {vendor.price != null
                          ? `PKR ${vendor.price}`
                          : `MOQ: ${vendor.moq}`}
                      </span>
                    </div>
                  </div>

                  <h3 className="text-base sm:text-lg font-bold text-blue-950 tracking-tight mb-1 flex flex-wrap items-center gap-2">
                    <span className="break-words">{vendor.company}</span>
                    {isUserVerified(vendor) && (
                      <VerifiedBadge user={vendor} size="sm" />
                    )}
                  </h3>

                  <p className="text-xs text-gray-400 flex items-start gap-1 mb-3">
                    <span className="shrink-0" aria-hidden="true">
                      📍
                    </span>
                    <span className="break-words">{vendor.location}</span>
                  </p>

                  <p className="text-gray-600 text-xs sm:text-sm leading-relaxed italic mb-4 break-words">
                    &ldquo;{vendor.description}&rdquo;
                  </p>

                  <div className="flex flex-wrap gap-1.5 mb-5">
                    {(vendor.tags ?? []).map((tag, idx) => (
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
                      Point of Contact
                    </p>
                    <p className="text-xs font-bold text-gray-800 truncate">
                      {vendor.manager}
                    </p>
                  </div>
                  <button
                    type="button"
                    className="w-full sm:w-auto bg-blue-950 hover:bg-blue-900 text-white text-xs font-semibold px-4 py-2.5 rounded-lg transition shrink-0 shadow-sm"
                  >
                    Contact Unit
                  </button>
                </div>
              </div>
            </div>
          );
        })}
      </Slider>
    </div>
  );
}
