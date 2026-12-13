import React from "react";
import { Rocket } from "lucide-react";

/**
 * Shared Upstart brand mark — Lucide icon instead of letter/emoji logos.
 */
export default function BrandMark({
  size = "md",
  className = "",
  iconClassName = "",
  tone = "brand",
}) {
  const sizes = {
    sm: "w-8 h-8 rounded-lg",
    md: "w-12 h-12 rounded-2xl",
    lg: "w-14 h-14 rounded-2xl",
  };
  const iconSizes = {
    sm: 16,
    md: 22,
    lg: 26,
  };

  const tones = {
    brand: "bg-blue-600 text-white shadow-md shadow-blue-600/20",
    light: "bg-white/10 text-white ring-1 ring-white/15",
    admin: "bg-indigo-500/20 text-indigo-200 ring-1 ring-indigo-400/30",
    soft: "bg-blue-50 text-blue-700 ring-1 ring-blue-100",
  };

  return (
    <div
      className={`${sizes[size] ?? sizes.md} ${tones[tone] ?? tones.brand} flex items-center justify-center ${className}`}
      aria-hidden="true"
    >
      <Rocket size={iconSizes[size] ?? iconSizes.md} strokeWidth={2} className={iconClassName} />
    </div>
  );
}
