/** Normalize ASP.NET role payloads (strings or objects) into { id, name }. */
export function normalizeRoles(data) {
  const rawList = Array.isArray(data)
    ? data
    : data?.data ?? data?.roles ?? data?.value ?? data?.$values ?? [];

  if (!Array.isArray(rawList))
  {
    return [];
  }

  return dedupeRoles(
    rawList
      .map((role, index) => {
        if (typeof role === "string") {
          return { id: `role-${index}`, name: canonicalizeRoleName(role) };
        }

        const name =
          role?.name ??
          role?.roleName ??
          role?.RoleName ??
          role?.title ??
          "";

        const id = role?.id ?? role?.roleId ?? role?.Id ?? `role-${index}`;

        return { id, name: canonicalizeRoleName(String(name).replace(/"/g, "").trim()) };
      })
      .filter((role) => role.name.length > 0)
  );
}

/** Map legacy / mixed-case role labels to canonical PascalCase. */
export function canonicalizeRoleName(name) {
  const value = String(name ?? "").trim().toLowerCase();
  switch (value) {
    case "admin":
      return "Admin";
    case "entrepreneur":
    case "entrepreneure":
      return "Entrepreneur";
    case "mentor":
      return "Mentor";
    case "vendor":
      return "Vendor";
    case "marketing":
    case "markerting":
      return "Marketing";
    case "courier":
    case "courior":
      return "Courier";
    default:
      return String(name ?? "").replace(/"/g, "").trim();
  }
}

/** Remove duplicate roles by canonical name. */
export function dedupeRoles(roles) {
  const byKey = new Map();

  for (const role of roles) {
    const canonical = canonicalizeRoleName(role.name);
    const key = canonical.toLowerCase();
    if (!key)
    {
      continue;
    }

    if (!byKey.has(key)) {
      byKey.set(key, { ...role, name: canonical });
    }
  }

  return Array.from(byKey.values());
}

/** Roles shown on signup — exclude admin; accept any casing from the API. */
export function getSignupRoles(roles) {
  return dedupeRoles(
    normalizeRoles(roles).filter(
      (role) => role.name.toLowerCase() !== "admin"
    )
  );
}
