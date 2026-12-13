import React from "react";

export default function CardGrid({ items }) {
  return (
    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
      {items.map((item) => (
        <div key={item.title} className="bg-white rounded-xl shadow-md p-6 hover:shadow-lg transition">
          <p className="text-2xl mb-3">{item.icon}</p>
          <h3 className="font-semibold text-lg text-slate-900">{item.title}</h3>
          <p className="text-slate-600 text-sm mt-2">{item.desc}</p>
          <button className="mt-4 px-4 py-2 bg-blue-500 text-white rounded-lg hover:bg-blue-600 transition">
            {item.action}
          </button>
        </div>
      ))}
    </div>
  );
}
