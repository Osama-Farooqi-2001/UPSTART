import React from "react";

export default function StatCardGrid({ cards }) {
  return (
    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6 mb-8">
      {cards.map((card) => (
        <div key={card.title} className="bg-white rounded-xl shadow-md p-6">
          <p className="text-3xl mb-3">{card.icon}</p>
          <h3 className="font-semibold text-lg text-slate-900">{card.title}</h3>
          <p className="text-4xl font-bold text-slate-900 mt-3">{card.value}</p>
          <p className="text-slate-600 text-sm mt-2">{card.subtitle}</p>
        </div>
      ))}
    </div>
  );
}
