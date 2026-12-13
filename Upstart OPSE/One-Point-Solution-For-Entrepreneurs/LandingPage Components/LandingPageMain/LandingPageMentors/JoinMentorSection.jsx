// src/components/Mentors/JoinMentorSection.jsx
import React from "react";
import AuthNavLink from "../../../src/components/AuthNavLink";

export default function JoinMentorSection() {
  return (
    <section id="join-mentor" className="w-full my-12 bg-blue-950 text-white rounded-2xl p-8 md:p-12 shadow-xl border border-blue-900 relative overflow-hidden">
      {/* Visual background gradient accent matching mentor sub-theme */}
      <div className="absolute -bottom-8 -right-8 w-48 h-48 bg-blue-500/10 rounded-full blur-2xl pointer-events-none"></div>

      <div className="max-w-3xl mx-auto flex flex-col md:flex-row items-center justify-between gap-8 relative z-10">
        <div className="text-center md:text-left">
          <span className="text-[10px] bg-blue-600 text-white font-bold uppercase tracking-widest px-2.5 py-1 rounded">
            Share Your Industry Expertise
          </span>
          <h3 className="text-xl sm:text-2xl font-bold font-sans tracking-tight mt-3 text-white">
            Want to guide the next generation of Pakistani creators?
          </h3>
          <p className="text-gray-300 text-xs sm:text-sm mt-2 max-w-xl leading-relaxed">
            Join our advisory pool as a verified expert. Help entrepreneurs navigate perfume chemistry, bulk glass sourcing, packaging print lines, or artisan jewelry tooling layouts.
          </p>
        </div>

        <div className="shrink-0 w-full md:w-auto text-center">
          <AuthNavLink
            to="/signup"
            className="block w-full md:inline-block bg-blue-600 hover:bg-blue-500 text-white text-sm font-semibold px-6 py-3 rounded-xl transition shadow-md whitespace-nowrap"
          >
            Apply as Verified Advisor
          </AuthNavLink>
          <p className="text-[10px] text-gray-400 mt-2">
            Flexible, high-impact remote consulting.
          </p>
        </div>
      </div>
    </section>
  );
}