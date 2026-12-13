import React from "react";

export default function SaaSHeroSection({
  badge,
  title,
  highlight,
  description,
  stats = [],
}) {
  return (
    <section className="w-full bg-blue-950 text-white py-12 md:py-16 px-4 sm:px-6 rounded-2xl shadow-lg border border-blue-900">
      <div className="max-w-4xl mx-auto text-center">
        <span className="text-[11px] font-bold tracking-widest text-blue-400 uppercase bg-blue-900/60 px-3 py-1 rounded-full border border-blue-800">
          {badge}
        </span>

        <h1 className="text-2xl sm:text-3xl md:text-4xl font-bold mt-4 text-white">
          {title}{" "}
          {highlight && <span className="text-blue-400">{highlight}</span>}
        </h1>

        <p className="text-gray-300 text-sm sm:text-base mt-3 max-w-2xl mx-auto leading-relaxed">
          {description}
        </p>

        {stats.length > 0 && (
          <div className="grid grid-cols-3 gap-2 sm:gap-6 max-w-lg mx-auto mt-10 pt-8 border-t border-blue-900/60 text-center">
            {stats.map((stat, i) => (
              <div
                key={stat.label}
                className={i === 1 ? "border-x border-blue-900/60" : ""}
              >
                <p className="text-xl sm:text-2xl font-bold font-mono text-blue-400">
                  {stat.value}
                </p>
                <p className="text-[10px] font-medium uppercase tracking-wider text-gray-400 mt-1">
                  {stat.label}
                </p>
              </div>
            ))}
          </div>
        )}
      </div>
    </section>
  );
}
