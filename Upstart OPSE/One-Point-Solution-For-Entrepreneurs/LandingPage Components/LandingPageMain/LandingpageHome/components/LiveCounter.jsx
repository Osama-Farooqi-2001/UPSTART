import React, { useEffect, useState } from "react";
import API from "../../../../src/api/api";

export default function LiveCounter() {
  const [stats, setStats] = useState({
    entrepreneurs: 4,
    mentors: 3,
    vendors: 3,
  });

  useEffect(() => {
    API.get("/public/stats")
      .then((res) => {
        const d = res.data ?? {};
        setStats({
          entrepreneurs: d.heroEntrepreneurs ?? d.entrepreneurs ?? 4,
          mentors: d.mentors ?? 3,
          vendors: d.vendors ?? 3,
        });
      })
      .catch(() => {
        /* keep defaults */
      });
  }, []);

  const fmt = (n) => `${Math.max(Number(n) || 0, 0)}+`;

  return (
    <div className="w-full bg-white border-y border-gray-200 py-8">
      <div className="max-w-4xl mx-auto px-6 flex flex-col sm:flex-row justify-between items-center gap-8">
        <div className="flex flex-col items-center sm:items-start text-center sm:text-left flex-1">
          <span className="text-4xl font-bold text-blue-900 font-mono">
            {fmt(stats.entrepreneurs)}
          </span>
          <span className="text-xs font-semibold text-blue-600 uppercase tracking-wider mt-1">
            Active Entrepreneurs
          </span>
        </div>
        <div className="hidden sm:block h-8 w-px bg-gray-200" />
        <div className="flex flex-col items-center flex-1">
          <span className="text-4xl font-bold text-blue-900 font-mono">
            {fmt(stats.mentors)}
          </span>
          <span className="text-xs font-semibold text-blue-600 uppercase tracking-wider mt-1">
            Expert Mentors
          </span>
        </div>
        <div className="hidden sm:block h-8 w-px bg-gray-200" />
        <div className="flex flex-col items-center sm:items-end text-center sm:text-right flex-1">
          <span className="text-4xl font-bold text-blue-900 font-mono">
            {fmt(stats.vendors)}
          </span>
          <span className="text-xs font-semibold text-blue-600 uppercase tracking-wider mt-1">
            Verified Suppliers
          </span>
        </div>
      </div>
    </div>
  );
}
