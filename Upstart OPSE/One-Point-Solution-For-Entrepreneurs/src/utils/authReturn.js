const STORAGE_KEY = "authReturnTo";

export const AUTH_PATHS = [
  "/login",
  "/signup",
  "/forgot-password",
  "/reset-password",
  "/verify-otp",
];

export function isAuthPath(path) {
  if (!path)
  {
    return false;
  }
  return AUTH_PATHS.some((auth) => path === auth || path.startsWith(`${auth}?`));
}

/** Remember where the user was before opening auth (from Link state). */
export function rememberAuthReturn(from) {
  if (from && !isAuthPath(from)) {
    sessionStorage.setItem(STORAGE_KEY, from);
  }
}

/** Path to return to when closing auth (X), default home. */
export function getAuthReturnTo(location) {
  const fromState = location?.state?.from;
  if (fromState && !isAuthPath(fromState))
  {
    return fromState;
  }

  const stored = sessionStorage.getItem(STORAGE_KEY);
  if (stored && !isAuthPath(stored))
  {
    return stored;
  }

  return "/";
}

/** React Router `state` for links that open login/signup from a normal page. */
export function authLinkState(location) {
  const pathname = location?.pathname ?? "/";
  if (!isAuthPath(pathname)) {
    return { from: pathname };
  }
  return { from: getAuthReturnTo(location) };
}

/** Leave auth and go back to the page the user was on before login/signup. */
export function exitAuth(navigate, location) {
  const target = getAuthReturnTo(location);
  sessionStorage.removeItem(STORAGE_KEY);
  navigate(target, { replace: true });
}

/** Programmatic navigation to an auth route while preserving return path. */
export function navigateToAuth(navigate, authPath, fromPath) {
  const from =
    fromPath && !isAuthPath(fromPath) ? fromPath : getAuthReturnTo({ state: {} });
  rememberAuthReturn(from);
  navigate(authPath, { state: { from } });
}
