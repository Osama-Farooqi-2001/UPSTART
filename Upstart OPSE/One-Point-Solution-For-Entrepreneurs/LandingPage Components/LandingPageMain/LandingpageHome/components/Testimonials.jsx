import React from "react";
import Slider from "react-slick";
import "slick-carousel/slick/slick.css";
import "slick-carousel/slick/slick-theme.css";

export default function Testimonials({ items }) {
  const settings = {
    dots: false,
    infinite: true,
    speed: 900,
    slidesToShow: 2,
    slidesToScroll: 1,
    autoplay: true,
    autoplaySpeed: 4000,
    arrows: false,
    responsive: [
      { breakpoint: 1024, settings: { slidesToShow: 1, slidesToScroll: 1 } },
    ],
  };

  if (!items || items.length === 0)
  {
    return null;
  }

  return (
    <section className="w-full bg-gray-50 py-20 px-6 border-t border-gray-200">
      <div className="max-w-6xl mx-auto">
        <div className="text-center mb-12">
          <h3 className="text-2xl font-bold text-blue-950">Ecosystem Feedback</h3>
          <p className="text-gray-500 text-sm mt-1">
            What local founders are saying about our platform
          </p>
        </div>

        <div className="testimonial-slider-container">
          <Slider {...settings}>
            {items.map((t, index) => (
              <div key={index} className="px-4 outline-none pb-4">
                <div className="saas-card p-8 min-h-[200px] flex flex-col justify-between h-full">
                  <p className="text-gray-600 text-base italic leading-relaxed mb-6">
                    &ldquo;{t.quote}&rdquo;
                  </p>
                  <div>
                    <h4 className="text-base font-bold text-blue-950">{t.author}</h4>
                    <p className="text-xs font-semibold text-blue-600 uppercase tracking-wider mt-1">
                      {t.role}
                    </p>
                  </div>
                </div>
              </div>
            ))}
          </Slider>
        </div>
      </div>
    </section>
  );
}
