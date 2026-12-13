// Copy into your React app: src/components/VerifiedUserBadge.jsx
import { VERIFIED_USER_LOGO } from '../constants/images';

const API_BASE = import.meta.env.VITE_API_URL ?? 'http://localhost:5185';

/**
 * Renders verified badge only when admin has approved the user.
 * @param {boolean} isVerified - from API: profile.isVerified, card.isVerified, user.isVerified
 * @param {string} [profileImageUrl] - relative (/uploads/...) or absolute URL
 * @param {string} [alt] - avatar alt text
 * @param {string} [className] - wrapper class
 */
export default function VerifiedUserBadge({
  isVerified,
  profileImageUrl,
  alt = 'User avatar',
  className = 'verified-user-avatar',
  size = 48,
}) {
  const src = profileImageUrl
    ? profileImageUrl.startsWith('http')
      ? profileImageUrl
      : `${API_BASE}${profileImageUrl}`
    : null;

  return (
    <div className={className} style={{ position: 'relative', width: size, height: size }}>
      {src ? (
        <img
          src={src}
          alt={alt}
          width={size}
          height={size}
          style={{ borderRadius: '50%', objectFit: 'cover', width: size, height: size }}
        />
      ) : (
        <div
          style={{
            width: size,
            height: size,
            borderRadius: '50%',
            background: '#e5e7eb',
          }}
        />
      )}
      {isVerified && (
        <img
          src={VERIFIED_USER_LOGO}
          alt="Verified"
          title="Verified by Upstart admin"
          style={{
            position: 'absolute',
            right: -2,
            bottom: -2,
            width: Math.round(size * 0.4),
            height: Math.round(size * 0.4),
          }}
        />
      )}
    </div>
  );
}

/*
Usage on provider cards / user lists:

import VerifiedUserBadge from '../components/VerifiedUserBadge';

<VerifiedUserBadge
  isVerified={provider.isVerified}
  profileImageUrl={provider.profileImageUrl}
  alt={provider.displayName}
/>

Backend fields: isVerified, showVerifiedBadge, verificationStatus === 'Verified'
Only show badge when isVerified is true (not Pending/Submitted/Rejected).
*/
