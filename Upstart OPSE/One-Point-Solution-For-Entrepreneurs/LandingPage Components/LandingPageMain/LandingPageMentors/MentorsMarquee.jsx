import React from "react";
import Slider from "react-slick";

import "slick-carousel/slick/slick.css";
import "slick-carousel/slick/slick-theme.css";

export default function MentorsMarquee({ items }) {
  const settings = {
    dots: false,
    infinite: true,
    speed: 900,
    slidesToShow: 1, // Single prominent card layout
    slidesToScroll: 1,
    autoplay: true,
    autoplaySpeed: 4500,
    arrows: false,
  };

  return (
    <div className="w-full my-8 bg-white border border-gray-200 rounded-2xl p-6 sm:p-8 shadow-md">
      <div className="flex items-center gap-2 mb-5 px-1">
        <span className="w-2.5 h-2.5 rounded-full bg-blue-600 animate-pulse"></span>
        <h3 className="text-sm font-bold uppercase tracking-widest text-blue-950 font-sans">
          Featured Advisor This Week
        </h3>
      </div>

      <div className="w-full">
        <Slider {...settings}>
          {items.slice(0, 3).map((mentor) => (
            <div key={`spotlight-${mentor.id}`} className="px-1 outline-none">
              <div className="bg-slate-50 border border-slate-200 rounded-xl p-8 flex flex-col sm:flex-row sm:items-center justify-between gap-6 min-h-[160px]">
                <div className="min-w-0 flex-1">
                  <div className="flex items-center gap-3">
                    <h4 className="font-bold text-lg sm:text-xl text-blue-950 tracking-tight">
                      {mentor.name}
                    </h4>
                    <span className="text-[10px] bg-blue-950 text-white font-mono px-2 py-0.5 rounded">
                      Exp: {mentor.experience}
                    </span>
                  </div>
                  <p className="text-sm font-medium text-blue-600 mt-1">
                    {mentor.role} at <strong className="text-slate-700">{mentor.company}</strong>
                  </p>
                  <p className="text-xs sm:text-sm text-gray-600 italic mt-3 bg-white/60 p-3 rounded-lg border border-slate-100 line-clamp-1">
                    "{mentor.bio}"
                  </p>
                </div>
                
                <div className="flex flex-row sm:flex-col items-center sm:items-end justify-between sm:justify-center gap-3 shrink-0 pt-4 sm:pt-0 border-t sm:border-t-0 border-slate-200">
                  <span className="text-xs sm:text-sm font-bold bg-blue-100 text-blue-800 px-4 py-1.5 rounded-lg border border-blue-200 shadow-sm">
                    {mentor.specialty}
                  </span>
                  <span className="text-xs text-blue-600 font-bold tracking-wide flex items-center gap-1">
                    ● Available Online
                  </span>
                </div>
              </div>
            </div>
          ))}
        </Slider>
      </div>
    </div>
  );
}