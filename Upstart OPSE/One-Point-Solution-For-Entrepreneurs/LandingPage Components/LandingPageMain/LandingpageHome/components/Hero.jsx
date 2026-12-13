import React from "react";
import { Link } from "react-router-dom";
import AuthNavLink from "../../../../src/components/AuthNavLink";

const barHeights = ["40%", "75%", "55%", "90%", "65%"];

export default function Hero() {
  return (
    <section className="bg-blue-950 text-white py-20 px-6 lg:px-24">
      <div className="max-w-7xl mx-auto flex flex-col lg:flex-row items-center gap-12">
        <div className="lg:w-1/2 space-y-6">
          <h1 className="text-4xl sm:text-5xl font-bold leading-tight">
            The centralized ecosystem for{" "}
            <span className="text-blue-400">e-commerce growth.</span>
          </h1>
          <p className="text-lg text-slate-300 max-w-lg leading-relaxed">
            Upstart bridges the gap between fragmented resources, providing a unified
            platform for sourcing, mentorship, and logistics.
          </p>
          <div className="flex flex-wrap gap-4 pt-2">
            <AuthNavLink
              to="/signup"
              className="bg-blue-600 hover:bg-blue-500 text-white px-8 py-3 rounded-lg font-semibold transition shadow-md"
            >
              Get Started
            </AuthNavLink>
            <Link
              to="/marketplace"
              className="border border-white/30 text-white px-8 py-3 rounded-lg font-semibold hover:bg-white/10 transition"
            >
              Explore Marketplace
            </Link>
            <Link
              to="/mentors"
              className="border border-blue-400/50 text-blue-100 px-8 py-3 rounded-lg font-semibold hover:bg-blue-900/50 transition"
            >
              Find Mentors
            </Link>
          </div>
        </div>

        <div className="lg:w-1/2 bg-blue-900/40 border border-blue-800/60 p-6 w-full rounded-2xl shadow-xl flex flex-col gap-4">
          <div className="flex items-center gap-2 border-b border-blue-800 pb-3">
            <div className="w-3 h-3 rounded-full bg-red-500" />
            <div className="w-3 h-3 rounded-full bg-yellow-500" />
            <div className="w-3 h-3 rounded-full bg-green-500" />
            <span className="text-xs text-blue-300 ml-2 font-mono">upstart-dashboard</span>
          </div>
          <div className="h-44 w-full flex items-end gap-2 pt-4 px-2">
            {barHeights.map((h, i) => (
              <div
                key={i}
                className="w-full bg-blue-500 rounded-t-md"
                style={{ height: h }}
              />
            ))}
          </div>
        </div>
      </div>
    </section>
  );
}
