import React from "react";
import { Link } from "react-router-dom";
import { Store, GraduationCap, ArrowRight } from "lucide-react";

export default function ServicesGrid() {
  return (
    <section className="bg-gray-50 py-16 px-6">
      <div className="max-w-6xl mx-auto grid lg:grid-cols-2 gap-8">
        <div className="bg-blue-950 p-10 rounded-2xl text-white shadow-md flex flex-col justify-between min-h-[240px]">
          <div>
            <div className="mb-4 inline-flex h-10 w-10 items-center justify-center rounded-xl bg-blue-800/80 text-blue-200">
              <Store size={20} strokeWidth={2} aria-hidden="true" />
            </div>
            <h4 className="text-blue-400 font-mono mb-1 uppercase tracking-widest text-xs font-semibold">
              Platform Core
            </h4>
            <h3 className="text-2xl font-bold mb-2">The Sourcing Exchange</h3>
            <p className="text-slate-300 text-sm max-w-md">
              A hub for raw materials, inventories, and packaging manufacturers.
            </p>
          </div>
          <Link
            to="/marketplace"
            className="text-white text-sm font-semibold hover:text-blue-300 transition mt-6 inline-flex items-center gap-2 w-fit"
          >
            Explore Vendors
            <ArrowRight size={16} aria-hidden="true" />
          </Link>
        </div>

        <div className="bg-white p-10 rounded-2xl border border-gray-200 shadow-sm flex flex-col justify-between min-h-[240px]">
          <div>
            <div className="mb-4 inline-flex h-10 w-10 items-center justify-center rounded-xl bg-blue-50 text-blue-600 ring-1 ring-blue-100">
              <GraduationCap size={20} strokeWidth={2} aria-hidden="true" />
            </div>
            <h4 className="text-blue-600 font-mono mb-1 uppercase tracking-widest text-xs font-semibold">
              Strategic Advisory
            </h4>
            <h3 className="text-2xl font-bold text-blue-950 mb-2">Consultation Matrix</h3>
            <p className="text-slate-600 text-sm max-w-md">
              Connect with vetted professionals for logistics, operations, and scaling.
            </p>
          </div>
          <Link
            to="/mentors"
            className="text-blue-950 text-sm font-bold mt-6 inline-flex items-center gap-2 w-fit hover:text-blue-800 transition"
          >
            Find Mentors
            <ArrowRight size={16} aria-hidden="true" />
          </Link>
        </div>
      </div>
    </section>
  );
}
