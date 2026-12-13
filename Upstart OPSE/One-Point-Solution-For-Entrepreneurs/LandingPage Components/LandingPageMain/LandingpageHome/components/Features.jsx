import React from "react";
import { Package, Users, Truck } from "lucide-react";

export default function Features() {
  const feats = [
    {
      title: "Scalable Sourcing",
      desc: "Connect with verified manufacturers directly.",
      icon: Package,
    },
    {
      title: "Expert Advisory",
      desc: "On-demand consultation with industry veterans.",
      icon: Users,
    },
    {
      title: "Smart Fulfillment",
      desc: "Real-time tracking and courier integration.",
      icon: Truck,
    },
  ];

  return (
    <section className="bg-gray-50 py-20 px-6 text-center">
      <h2 className="text-3xl font-bold text-blue-950 mb-4">Engineered for Efficiency</h2>
      <p className="text-slate-500 max-w-lg mx-auto mb-12 text-sm">
        Everything you need to manage sourcing, mentors, and logistics in one place.
      </p>

      <div className="grid md:grid-cols-3 gap-8 max-w-6xl mx-auto">
        {feats.map((f) => {
          const Icon = f.icon;
          return (
            <div key={f.title} className="saas-card p-8 text-left">
              <div className="w-12 h-12 bg-blue-50 border border-blue-100 rounded-xl mb-6 flex items-center justify-center">
                <Icon className="text-blue-600" size={22} strokeWidth={2} aria-hidden="true" />
              </div>
              <h3 className="text-xl font-bold text-blue-950 mb-3">{f.title}</h3>
              <p className="text-slate-600 text-sm leading-relaxed">{f.desc}</p>
            </div>
          );
        })}
      </div>
    </section>
  );
}
