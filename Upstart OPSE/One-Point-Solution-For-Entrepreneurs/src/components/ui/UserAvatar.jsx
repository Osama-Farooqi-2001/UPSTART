import React from "react";
import VerifiedBadge from "./VerifiedBadge";
import { isUserVerified, resolveMediaUrl } from "../../utils/profileUtils";

const FALLBACK_EMOJI = {
  mentor: "🎓",
  vendor: "🏪",
  courier: "🚚",
  marketing: "📣",
  entrepreneur: "👤",
  admin: "🛡️",
  default: "👤",
};

export default function UserAvatar({
  user,
  name,
  role,
  imageUrl,
  isVerified,
  size = "md",
  className = "",
  showVerifiedBadge = true,
}) {
  const displayName =
    name ?? user?.displayName ?? user?.userName ?? user?.username ?? user?.name ?? "?";
  const normalizedRole = String(role ?? user?.role ?? "").toLowerCase();
  const src = resolveMediaUrl(
    imageUrl ?? user?.profileImageUrl ?? user?.avatarUrl ?? user?.profilePictureUrl
  );
  const verified =
    typeof isVerified === "boolean" ? isVerified : isUserVerified(user);

  const box = {
    sm: "w-10 h-10 text-lg",
    md: "w-12 h-12 text-xl",
    lg: "w-20 h-20 text-3xl",
    xl: "w-24 h-24 text-4xl",
  };

  const badgeSize = size === "xl" || size === "lg" ? "lg" : size === "sm" ? "sm" : "md";
  const emoji = FALLBACK_EMOJI[normalizedRole] ?? FALLBACK_EMOJI.default;
  const initial = (displayName.charAt(0) || "?").toUpperCase();

  return (
    <div className={`relative inline-flex shrink-0 ${className}`}>
      <div
        className={`${box[size] ?? box.md} rounded-2xl overflow-hidden bg-gradient-to-br from-blue-100 to-indigo-100 border border-slate-200 flex items-center justify-center font-bold text-blue-800 shadow-sm`}
      >
        {src ? (
          <img src={src} alt="" className="w-full h-full object-cover" />
        ) : (
          <span aria-hidden>{emoji !== "👤" ? emoji : initial}</span>
        )}
      </div>
      {showVerifiedBadge && verified && (
        <span className="absolute -bottom-0.5 -right-0.5 rounded-full bg-white p-0.5 shadow ring-1 ring-slate-200">
          <VerifiedBadge isVerified size={badgeSize} />
        </span>
      )}
    </div>
  );
}
