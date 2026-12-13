import { PERMISSIONS, ROLE_PERMISSIONS } from "../constants/permissions";
import { VIEW_PERMISSIONS } from "../constants/views";
import { ROLES, isAdminRole, normalizeRole } from "../constants/roles";

export function getPermissionsForUser({ role, isSuperAdmin }) {
  if (isSuperAdmin) {
    return new Set(Object.values(PERMISSIONS));
  }

  if (isAdminRole(role, isSuperAdmin)) {
    return new Set(ROLE_PERMISSIONS[ROLES.ADMIN]);
  }

  const normalized = normalizeRole(role);
  const permissions = ROLE_PERMISSIONS[normalized] ?? ROLE_PERMISSIONS[ROLES.USER] ?? [];
  return new Set(permissions);
}

export function createPermissionChecker(auth) {
  const permissions = getPermissionsForUser(auth);

  const hasPermission = (permission) => {
    if (!permission)
    {
      return true;
    }
    if (auth.isSuperAdmin)
    {
      return true;
    }
    return permissions.has(permission);
  };

  const canAccessView = (viewKey) => {
    const required = VIEW_PERMISSIONS[viewKey];
    return hasPermission(required);
  };

  return { hasPermission, canAccessView, permissions };
}
