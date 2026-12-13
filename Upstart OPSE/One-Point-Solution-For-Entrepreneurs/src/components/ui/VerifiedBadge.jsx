import React from "react";
import { BadgeCheck } from "lucide-react";
import { isUserVerified } from "../../utils/profileUtils";

/**
 * Shown only when the user/provider is admin-verified (isVerified / status).
 */
export default function VerifiedBadge({
  user,
  isVerified: isVerifiedProp,
  size = "md",
  className = "",
  showLabel = false,
}) {
  const verified =
    typeof isVerifiedProp === "boolean" ? isVerifiedProp : isUserVerified(user);

  if (!verified)
  {
    return null;
  }

  const sizes = {
    sm: 14,
    md: 18,
    lg: 24,
  };

  return (
    <span
      className={`inline-flex items-center gap-1 shrink-0 ${className}`}
      title="Verified by Upstart admin"
    >
      <BadgeCheck
        size={sizes[size] ?? sizes.md}
        className="text-teal-600 fill-teal-600/15"
        strokeWidth={2}
        aria-label="Verified user"
      />
      {showLabel && (
        <span className="text-xs font-semibold text-emerald-700">Verified</span>
      )}
    </span>
  );
}
