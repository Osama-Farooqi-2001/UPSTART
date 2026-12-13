import React from "react";

export default function AboutHero() {
  return (
    <section className="bg-blue-950 text-white py-20 px-6 lg:px-24">
      <div className="max-w-4xl mx-auto text-center space-y-6">
        <h4 className="text-blue-400 uppercase tracking-widest font-semibold text-sm">
          Our Origin
        </h4>
        <h1 className="text-4xl sm:text-5xl font-bold leading-tight">
          Bridging the gap between{" "}
          <span className="text-blue-400">ambition and execution.</span>
        </h1>
        <p className="text-lg text-slate-300 leading-relaxed max-w-2xl mx-auto">
          Upstart was built so entrepreneurs can find sourcing, mentors, and logistics
          in one place instead of scattered across many tools.
        </p>
      </div>
    </section>
  );
}
