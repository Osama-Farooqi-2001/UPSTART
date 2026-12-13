function normalizeRole(role = "") {
  const value = String(role ?? "").replace(/"/g, "").trim().toLowerCase();
  if (value === "entrepreneure")
  {
    return "entrepreneur";
  }
  if (value === "markerting")
  {
    return "marketing";
  }
  if (value === "courior")
  {
    return "courier";
  }
  return value;
}

export function getDashboardByRole(role = "", isSuperAdmin = false) {
  const normalized = normalizeRole(role);

  if (isSuperAdmin || normalized === "admin")
  {
    return "/dashboard/admin";
  }

  switch (normalized) {
    case "entrepreneur": return "/dashboard/entrepreneur";
    case "mentor": return "/dashboard/mentor";
    case "vendor": return "/dashboard/vendor";
    case "marketing": return "/dashboard/marketing";
    case "courier": return "/dashboard/courior";
    // Prefer a dashboard shell over bouncing authenticated users back to login.
    default: return "/dashboard/entrepreneur";
  }
}

export function normalizeDashboardRole(role = "") {
  return normalizeRole(role);
}

/** Admin (and SuperAdmin) never go through /profile/complete. */
export function skipsProfileCompletion(role = "", isSuperAdmin = false) {
  if (isSuperAdmin === true || isSuperAdmin === "true")
  {
    return true;
  }
  return normalizeRole(role) === "admin";
}

/**
 * After login / signup: non-admins with incomplete profiles → /profile/complete.
 * Admins always go straight to their dashboard.
 */
export function resolvePostAuthDestination({
  role = "",
  isSuperAdmin = false,
  requiresProfileCompletion = false,
  dashboardRoute,
  redirectTo,
} = {}) {
  const dash =
    dashboardRoute ||
    getDashboardByRole(role, isSuperAdmin);

  if (skipsProfileCompletion(role, isSuperAdmin)) {
    return {
      destination: dash === "/profile/complete" ? getDashboardByRole(role, true) : dash,
      requiresProfileCompletion: false,
      dashboardRoute: dash === "/profile/complete" ? getDashboardByRole(role, true) : dash,
    };
  }

  const needsProfile = Boolean(requiresProfileCompletion);
  return {
    destination: needsProfile
      ? "/profile/complete"
      : redirectTo && redirectTo !== "/profile/complete"
        ? redirectTo
        : dash,
    requiresProfileCompletion: needsProfile,
    dashboardRoute: dash,
  };
}
