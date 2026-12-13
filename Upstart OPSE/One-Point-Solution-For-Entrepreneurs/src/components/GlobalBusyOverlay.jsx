import React, { useEffect, useState } from "react";
import {
  installBusyClickCapture,
  subscribeBusy,
} from "../busy/busyController";

/**
 * Full-screen busy overlay using the project's established spinner animation.
 * Shown while button-driven work / API requests are in flight.
 */
export default function GlobalBusyOverlay() {
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    const unsub = subscribeBusy(setBusy);
    const uninstall = installBusyClickCapture();
    return () => {
      unsub();
      uninstall();
    };
  }, []);

  if (!busy) {
    return null;
  }

  return (
    <div
      className="fixed inset-0 z-[9999] flex items-center justify-center bg-slate-900/35 backdrop-blur-[1px]"
      role="status"
      aria-live="polite"
      aria-busy="true"
      aria-label="Working"
    >
      <div className="flex flex-col items-center gap-3 rounded-2xl bg-white px-8 py-7 shadow-xl ring-1 ring-slate-200">
        <div className="h-10 w-10 animate-spin rounded-full border-4 border-blue-200 border-t-blue-600" />
        <p className="text-sm font-medium text-slate-600">Working…</p>
      </div>
    </div>
  );
}
