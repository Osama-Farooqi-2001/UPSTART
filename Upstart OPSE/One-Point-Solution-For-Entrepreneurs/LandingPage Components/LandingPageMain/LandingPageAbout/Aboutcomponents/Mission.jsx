import React from "react";

export default function Mission() {
  return (
    <section className="bg-white py-24 px-6 lg:px-24">
      <div className="max-w-6xl mx-auto flex flex-col lg:flex-row gap-16 items-center">
        <div className="lg:w-1/2">
          <h2 className="text-3xl font-bold text-blue-950 mb-6">The Ecosystem Gap</h2>
          <p className="text-slate-600 text-lg mb-4">
            Aspiring e-commerce leaders often fail not for lack of talent, but due to fragmented logistics, unreliable sourcing, and isolated decision-making.
          </p>
          <p className="text-slate-600 text-lg">
            Our mission is to centralize the professional network, providing a high-performance infrastructure where sourcing, advisory, and transit operate as one.
          </p>
        </div>
        <div className="lg:w-1/2 grid grid-cols-2 gap-4">
          <div className="p-6 bg-slate-50 rounded-xl border border-slate-100">
            <h3 className="text-4xl font-bold text-blue-600 mb-2">90%</h3>
            <p className="text-sm text-blue-950 font-semibold">Centralized Workflow</p>
          </div>
          <div className="p-6 bg-blue-950 rounded-xl text-white">
            <h3 className="text-4xl font-bold text-blue-400 mb-2">24/7</h3>
            <p className="text-sm font-semibold">Advisory Access</p>
          </div>
          <div className="p-6 bg-slate-100 rounded-xl border border-slate-200">
            <h3 className="text-4xl font-bold text-blue-950 mb-2">50+</h3>
            <p className="text-sm font-semibold">Verified Partners</p>
          </div>
          <div className="p-6 bg-blue-600 rounded-xl text-white">
            <h3 className="text-4xl font-bold mb-2">0</h3>
            <p className="text-sm font-semibold">Resource Fragmentation</p>
          </div>
        </div>
      </div>
    </section>
  );
}