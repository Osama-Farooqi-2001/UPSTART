import React from 'react';
import { Mail, BookOpen, ArrowRight } from 'lucide-react';

export default function ContactInfo() {
  return (
    <div className="w-full lg:w-1/3 space-y-8">
      <div className="space-y-4">
        <h3 className="text-xl font-bold text-blue-950">Direct Support</h3>
        <div className="flex items-start gap-4 p-4 bg-blue-50 rounded-xl border border-blue-100">
          <span className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-white text-blue-600 ring-1 ring-blue-100">
            <Mail size={18} strokeWidth={2} aria-hidden="true" />
          </span>
          <div>
            <p className="font-bold text-blue-900 text-sm">Email Us</p>
            <p className="text-sm text-slate-600">support@upstart.com</p>
          </div>
        </div>
      </div>
      
      <div className="p-6 bg-slate-900 rounded-2xl text-white shadow-lg">
        <div className="mb-3 inline-flex h-9 w-9 items-center justify-center rounded-lg bg-white/10 text-blue-300">
          <BookOpen size={18} strokeWidth={2} aria-hidden="true" />
        </div>
        <h3 className="text-lg font-bold mb-2">Help Center</h3>
        <p className="text-sm text-slate-400 mb-4">Find instant answers in our documentation.</p>
        <button type="button" className="text-sm font-bold text-blue-400 hover:underline inline-flex items-center gap-1.5">
          View FAQ
          <ArrowRight size={14} aria-hidden="true" />
        </button>
      </div>
    </div>
  );
}
