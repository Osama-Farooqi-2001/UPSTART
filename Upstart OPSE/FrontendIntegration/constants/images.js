// Copy into your React app: src/constants/images.js
// Place verified-user-logo.svg (or .png) in src/assets/images/

import verifiedUserLogo from '../assets/images/verified-user-logo.svg';

/** Badge shown only when user.isVerified === true (admin-approved). */
export const VERIFIED_USER_LOGO = verifiedUserLogo;

// If you prefer public folder instead of import:
// export const VERIFIED_USER_LOGO = '/images/verified-user-logo.png';
