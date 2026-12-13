// src/components/Marketplace/JoinVendorSection.jsx
import React from "react";
import AuthNavLink from "../../../src/components/AuthNavLink";

export default function JoinVendorSection() {
  return (
    <section id="join-vendor" className="w-full my-12 bg-blue-950 text-white rounded-2xl p-8 md:p-12 shadow-xl border border-blue-900 relative overflow-hidden">
      {/* Visual background gradient accent */}
      <div className="absolute -bottom-8 -left-8 w-48 h-48 bg-blue-600/20 rounded-full blur-2xl pointer-events-none"></div>

      <div className="max-w-3xl mx-auto flex flex-col md:flex-row items-center justify-between gap-8 relative z-10">
        <div className="text-center md:text-left">
          <span className="text-[10px] bg-emerald-600 text-white font-bold uppercase tracking-widest px-2.5 py-1 rounded">
            Grow Your Factory Sales
          </span>
          <h3 className="text-xl sm:text-2xl font-bold font-sans tracking-tight mt-3 text-white">
            Are you a workshop or wholesale supplier in Karachi?
          </h3>
          <p className="text-gray-300 text-xs sm:text-sm mt-2 max-w-xl leading-relaxed">
            List your perfume bases, bottle printing lines, custom boxes, or jewelry workshops on UPSTART to connect with early-stage startup founders looking for low-MOQ sourcing partnerships.
          </p>
        </div>

        <div className="shrink-0 w-full md:w-auto text-center">
          <AuthNavLink
            to="/signup"
            className="block w-full md:inline-block bg-blue-600 hover:bg-blue-500 text-white text-sm font-semibold px-6 py-3 rounded-xl transition shadow-md whitespace-nowrap"
          >
            Apply as Verified Vendor
          </AuthNavLink>
          <p className="text-[10px] text-gray-400 mt-2">
            Zero listing fees for cottage industries.
          </p>
        </div>
      </div>
    </section>
  );
}