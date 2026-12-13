import React from "react";

export default function AuthPageShell({ children, className = "", onClose }) {
  return (
    <div className="min-h-screen bg-gradient-to-br from-slate-50 via-white to-blue-50/50 flex items-center justify-center py-12 px-4 sm:px-6 lg:px-8">
      <div
        className={`max-w-md w-full bg-white rounded-2xl border border-slate-200 shadow-lg relative ${className}`}
      >
        {onClose && (
          <div className="flex justify-end px-5 pt-5 sm:px-6 sm:pt-6">
            <button
              type="button"
              onClick={onClose}
              className="w-9 h-9 flex items-center justify-center text-slate-400 hover:text-slate-700 bg-slate-50 hover:bg-slate-100 border border-slate-200 rounded-full transition-colors duration-200 focus:outline-none focus:ring-2 focus:ring-blue-500/30 focus:ring-offset-2"
              title="Close and return to previous page"
              aria-label="Close and return to previous page"
            >
              <svg
                xmlns="http://www.w3.org/2000/svg"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
                strokeLinecap="round"
                strokeLinejoin="round"
                className="w-4 h-4"
                aria-hidden="true"
              >
                <line x1="18" y1="6" x2="6" y2="18" />
                <line x1="6" y1="6" x2="18" y2="18" />
              </svg>
            </button>
          </div>
        )}

        <div className={`px-8 pb-8 sm:px-10 sm:pb-10 ${onClose ? "pt-2 sm:pt-3" : "pt-8 sm:pt-10"}`}>
          {children}
        </div>
      </div>
    </div>
  );
}
