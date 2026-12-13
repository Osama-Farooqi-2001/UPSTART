import React from "react";

export default function ActionCardGrid({ items, onNavigate }) {
  return (
    <div className="grid gap-6 md:grid-cols-2 lg:grid-cols-3">
      {items.map((item) => (
        <div
          key={item.title}
          className="bg-white rounded-xl shadow-md p-6 hover:shadow-lg transition cursor-pointer"
          onClick={() => onNavigate(item.path)}
        >
          <p className="text-3xl mb-3">{item.icon}</p>
          <h4 className="font-semibold text-lg text-slate-900">{item.title}</h4>
          <p className="text-slate-600 text-sm mt-2">{item.desc}</p>
          <button
            type="button"
            className="mt-4 px-4 py-2 bg-blue-600 text-white rounded-lg hover:bg-blue-500 transition text-sm font-medium"
          >
            {item.action}
          </button>
        </div>
      ))}
    </div>
  );
}
