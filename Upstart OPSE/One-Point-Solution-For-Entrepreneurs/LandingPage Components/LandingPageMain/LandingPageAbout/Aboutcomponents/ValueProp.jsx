import React from "react";

export default function ValueProp() {
  const values = [
    { name: "Curated", desc: "Every vendor and mentor is vetted for enterprise-grade quality." },
    { name: "Connected", desc: "Seamless data flow between your sourcing and your shipping." },
    { name: "Committed", desc: "A platform built by developers who understand the scale of e-commerce." }
  ];

  return (
    <section className="bg-slate-50 py-24 px-6 lg:px-24">
      <div className="max-w-6xl mx-auto">
        <h2 className="text-center text-3xl font-bold text-blue-950 mb-16">The Eleventre Standard</h2>
        <div className="grid md:grid-cols-3 gap-8">
          {values.map((v, i) => (
            <div key={i} className="bg-white p-10 rounded-2xl shadow-sm border border-slate-200 hover:border-blue-400 transition-colors">
              <h3 className="text-xl font-bold text-blue-950 mb-4">{v.name}</h3>
              <p className="text-slate-600 leading-relaxed">{v.desc}</p>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}