export const ROLES = {
  ADMIN: "admin",
  ENTREPRENEUR: "entrepreneur",
  VENDOR: "vendor",
  MENTOR: "mentor",
  MARKETING: "marketing",
  COURIER: "courier",
  USER: "user",
};

export const SERVICE_PROVIDER_ROLES = [
  ROLES.VENDOR,
  ROLES.MENTOR,
  ROLES.MARKETING,
  ROLES.COURIER,
];

export function isServiceProvider(role) {
  return SERVICE_PROVIDER_ROLES.includes(normalizeRole(role));
}

export function normalizeRole(role) {
  const value = String(role || ROLES.USER).replace(/"/g, "").trim().toLowerCase();
  if (value === "entrepreneure")
  {
    return ROLES.ENTREPRENEUR;
  }
  if (value === "markerting")
  {
    return ROLES.MARKETING;
  }
  if (value === "courior")
  {
    return ROLES.COURIER;
  }
  return value;
}

export function isAdminRole(role, isSuperAdmin = false) {
  return isSuperAdmin || normalizeRole(role) === ROLES.ADMIN;
}
