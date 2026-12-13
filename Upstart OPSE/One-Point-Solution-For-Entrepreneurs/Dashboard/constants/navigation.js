import { PERMISSIONS } from "./permissions";
import { ROLES, isAdminRole, normalizeRole, isServiceProvider } from "./roles";

const notificationsSection = {
  label: "Notifications",
  icon: "Bell",
  permission: PERMISSIONS.NOTIFICATIONS_VIEW,
  children: [
    { label: "All Notifications", path: "/notifications", permission: PERMISSIONS.NOTIFICATIONS_VIEW },
    { label: "Send Notification", path: "/notifications/send", permission: PERMISSIONS.NOTIFICATIONS_SEND },
  ],
};

const dashboardLink = {
  label: "Dashboard",
  icon: "LayoutDashboard",
  path: "/dashboard",
  permission: PERMISSIONS.DASHBOARD_VIEW,
  children: null,
};

const discoverSection = {
  label: "Discover",
  icon: "Search",
  permission: PERMISSIONS.SEARCH_VIEW,
  children: [
    { label: "Find Vendors", path: "/find/vendors", permission: PERMISSIONS.CONNECTIONS_VENDORS },
    { label: "Find Mentors", path: "/find/mentors", permission: PERMISSIONS.CONNECTIONS_MENTORS },
    { label: "Find Marketing", path: "/find/marketing", permission: PERMISSIONS.CONNECTIONS_MARKETING },
    { label: "Find Couriers", path: "/find/courier", permission: PERMISSIONS.CONNECTIONS_COURIER },
    { label: "Discover Services", path: "/marketplace/services", permission: PERMISSIONS.MARKETPLACE_VIEW },
    { label: "Compare Services", path: "/marketplace/compare", permission: PERMISSIONS.MARKETPLACE_VIEW },
    { label: "Book 1-on-1 Session", path: "/mentor/book", permission: PERMISSIONS.CONNECTIONS_SESSIONS },
    { label: "Browse Users", path: "/find/users", permission: PERMISSIONS.CONNECTIONS_USERS },
  ],
};

const networkSection = {
  label: "Network",
  icon: "Handshake",
  permission: PERMISSIONS.CONNECTIONS_MY,
  children: [
    { label: "Pending", path: "/connections/pending", permission: PERMISSIONS.CONNECTIONS_PENDING },
    { label: "My Connections", path: "/connections/me", permission: PERMISSIONS.CONNECTIONS_MY },
    { label: "My Inquiries", path: "/inquiries/mine", permission: PERMISSIONS.INQUIRIES_MINE },
    { label: "Inquiry Inbox", path: "/inquiries/inbox", permission: PERMISSIONS.INQUIRIES_INBOX },
  ],
};

const marketplaceSection = {
  label: "Marketplace",
  icon: "Store",
  permission: PERMISSIONS.MARKETPLACE_VIEW,
  children: [
    { label: "Browse Products", path: "/marketplace", permission: PERMISSIONS.MARKETPLACE_VIEW },
    { label: "Discover Services", path: "/marketplace/services", permission: PERMISSIONS.MARKETPLACE_VIEW },
    { label: "Compare Services", path: "/marketplace/compare", permission: PERMISSIONS.MARKETPLACE_VIEW },
    { label: "Product Management", path: "/products", permission: PERMISSIONS.MARKETPLACE_MANAGE },
  ],
};

const commerceSection = {
  label: "Commerce",
  icon: "ShoppingCart",
  permission: PERMISSIONS.ORDERS_VIEW,
  children: [
    { label: "Cart", path: "/cart", permission: PERMISSIONS.CART_VIEW },
    { label: "Orders", path: "/orders", permission: PERMISSIONS.ORDERS_VIEW },
  ],
};

const vendorProductsSection = {
  label: "Product Management",
  icon: "Package",
  permission: PERMISSIONS.MARKETPLACE_MANAGE,
  children: [
    { label: "Marketplace Overview", path: "/products", permission: PERMISSIONS.MARKETPLACE_MANAGE },
    { label: "Add New Product", path: "/products/new", permission: PERMISSIONS.MARKETPLACE_MANAGE },
    { label: "My Products", path: "/products/manage", permission: PERMISSIONS.MARKETPLACE_MANAGE },
    { label: "Manage Inventory", path: "/products/inventory", permission: PERMISSIONS.MARKETPLACE_MANAGE },
    { label: "Product Orders", path: "/products/orders", permission: PERMISSIONS.MARKETPLACE_MANAGE },
  ],
};

const messagesLink = {
  label: "Messages",
  icon: "MessagesSquare",
  path: "/messages",
  permission: PERMISSIONS.MESSAGES_VIEW,
  children: null,
};

const serviceProviderProfileSection = {
  label: "Gig Profile",
  icon: "BriefcaseBusiness",
  permission: PERMISSIONS.PROFILE_VIEW,
  children: [
    { label: "Public Profile", path: "/profile", permission: PERMISSIONS.PROFILE_VIEW },
    { label: "Edit Profile", path: "/profile/settings", permission: PERMISSIONS.PROFILE_EDIT },
    { label: "Service Pricing", path: "/profile/pricing", permission: PERMISSIONS.PRICING_MANAGE },
  ],
};

const ADMIN_NAV = [
  dashboardLink,
  messagesLink,
  marketplaceSection,
  commerceSection,
  vendorProductsSection,
  {
    label: "Manage Users",
    icon: "Users",
    permission: PERMISSIONS.USERS_VIEW,
    children: [
      { label: "All Users", path: "/users", permission: PERMISSIONS.USERS_VIEW },
      { label: "Add User", path: "/users/add", permission: PERMISSIONS.USERS_CREATE },
      { label: "User Roles", path: "/users/roles", permission: PERMISSIONS.USERS_ROLES_MANAGE },
    ],
  },
  notificationsSection,
  {
    label: "Network",
    icon: "Handshake",
    permission: PERMISSIONS.INQUIRIES_INBOX,
    children: [
      { label: "Inquiry Inbox", path: "/inquiries/inbox", permission: PERMISSIONS.INQUIRIES_INBOX },
    ],
  },
  {
    label: "Verification",
    icon: "ShieldCheck",
    permission: PERMISSIONS.VERIFICATION_VIEW,
    children: [
      { label: "Non-Verified Users", path: "/verification/non-verified", permission: PERMISSIONS.VERIFICATION_VIEW },
      { label: "All Users", path: "/verification/all", permission: PERMISSIONS.VERIFICATION_VIEW },
      { label: "Verification Approvals", path: "/verification/approvals", permission: PERMISSIONS.VERIFICATION_APPROVE },
      { label: "Product Approvals", path: "/products/approvals", permission: PERMISSIONS.PRODUCTS_APPROVE },
      { label: "Service Offerings", path: "/services/admin", permission: PERMISSIONS.SERVICES_ADMIN },
    ],
  },
  {
    label: "Reports",
    icon: "ChartColumnIncreasing",
    permission: PERMISSIONS.REPORTS_VIEW,
    children: [
      { label: "User Reports", path: "/reports/users", permission: PERMISSIONS.REPORTS_VIEW },
      { label: "Vendor Reports", path: "/reports/vendors", permission: PERMISSIONS.REPORTS_VIEW },
      { label: "Mentor Reports", path: "/reports/mentors", permission: PERMISSIONS.REPORTS_VIEW },
    ],
  },
];

const ENTREPRENEUR_NAV = [
  dashboardLink,
  messagesLink,
  marketplaceSection,
  commerceSection,
  {
    label: "My Account",
    icon: "UserRound",
    permission: PERMISSIONS.PROFILE_VIEW,
    children: [
      { label: "My Profile", path: "/profile", permission: PERMISSIONS.PROFILE_VIEW },
      { label: "Complete Profile", path: "/profile/settings", permission: PERMISSIONS.PROFILE_EDIT },
    ],
  },
  discoverSection,
  networkSection,
  notificationsSection,
];

const VENDOR_NAV = [
  dashboardLink,
  messagesLink,
  marketplaceSection,
  commerceSection,
  vendorProductsSection,
  serviceProviderProfileSection,
  networkSection,
  {
    label: "Browse",
    icon: "Search",
    permission: PERMISSIONS.CONNECTIONS_MENTORS,
    children: [
      { label: "Find Mentors", path: "/find/mentors", permission: PERMISSIONS.CONNECTIONS_MENTORS },
      { label: "Browse Users", path: "/find/users", permission: PERMISSIONS.CONNECTIONS_USERS },
    ],
  },
  notificationsSection,
];

const MENTOR_NAV = [
  dashboardLink,
  messagesLink,
  marketplaceSection,
  commerceSection,
  serviceProviderProfileSection,
  networkSection,
  {
    label: "Mentor Center",
    icon: "GraduationCap",
    permission: PERMISSIONS.CONNECTIONS_SESSIONS,
    children: [
      { label: "My Sessions", path: "/mentor/book", permission: PERMISSIONS.CONNECTIONS_SESSIONS },
      { label: "Availability", path: "/mentor/availability", permission: PERMISSIONS.CONNECTIONS_SESSIONS },
      { label: "Find Vendors", path: "/find/vendors", permission: PERMISSIONS.CONNECTIONS_VENDORS },
    ],
  },
  notificationsSection,
];

const MARKETING_NAV = [
  dashboardLink,
  messagesLink,
  marketplaceSection,
  commerceSection,
  serviceProviderProfileSection,
  networkSection,
  discoverSection,
  notificationsSection,
];

const COURIER_NAV = [
  dashboardLink,
  messagesLink,
  marketplaceSection,
  commerceSection,
  serviceProviderProfileSection,
  networkSection,
  {
    label: "Browse",
    icon: "Truck",
    permission: PERMISSIONS.CONNECTIONS_USERS,
    children: [
      { label: "Browse Users", path: "/find/users", permission: PERMISSIONS.CONNECTIONS_USERS },
    ],
  },
  notificationsSection,
];

const DEFAULT_NAV = [
  dashboardLink,
  {
    label: "My Profile",
    icon: "UserRound",
    permission: PERMISSIONS.PROFILE_VIEW,
    children: [
      { label: "View Profile", path: "/profile", permission: PERMISSIONS.PROFILE_VIEW },
      { label: "Edit Profile", path: "/profile/settings", permission: PERMISSIONS.PROFILE_EDIT },
    ],
  },
  discoverSection,
  notificationsSection,
];

const NAV_BY_ROLE = {
  [ROLES.ADMIN]: ADMIN_NAV,
  [ROLES.ENTREPRENEUR]: ENTREPRENEUR_NAV,
  [ROLES.VENDOR]: VENDOR_NAV,
  [ROLES.MENTOR]: MENTOR_NAV,
  [ROLES.MARKETING]: MARKETING_NAV,
  [ROLES.COURIER]: COURIER_NAV,
};

function filterNavByPermission(sections, hasPermission) {
  return sections
    .map((section) => {
      if (section.children) {
        const children = section.children.filter(
          (child) => !child.permission || hasPermission(child.permission)
        );
        if (children.length === 0)
        {
          return null;
        }
        return { ...section, children };
      }
      if (section.permission && !hasPermission(section.permission))
      {
        return null;
      }
      return section;
    })
    .filter(Boolean);
}

function buildFavoritesSection(count) {
  if (!count || count <= 0)
  {
    return null;
  }
  return {
    label: "Favorites",
    icon: "Bookmark",
    permission: PERMISSIONS.FAVORITES_VIEW,
    children: [
      { label: "Saved Providers", path: "/favorites", permission: PERMISSIONS.FAVORITES_VIEW },
    ],
  };
}

export function getNavSectionsForRole(role, isSuperAdmin, hasPermission, favoritesCount = 0) {
  const normalized = normalizeRole(role);

  let nav;
  if (isAdminRole(role, isSuperAdmin)) {
    nav = filterNavByPermission(ADMIN_NAV, hasPermission);
  } else {
    nav = filterNavByPermission(NAV_BY_ROLE[normalized] ?? DEFAULT_NAV, hasPermission);
  }

  const favoritesSection = buildFavoritesSection(favoritesCount);
  if (favoritesSection && hasPermission(PERMISSIONS.FAVORITES_VIEW)) {
    const dashboardIdx = nav.findIndex((s) => s.path === "/dashboard");
    nav.splice(dashboardIdx + 1, 0, favoritesSection);
  }

  return nav;
}

export { isServiceProvider };
