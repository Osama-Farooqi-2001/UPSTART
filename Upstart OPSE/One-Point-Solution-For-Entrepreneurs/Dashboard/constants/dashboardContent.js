import { ROLES, isAdminRole, normalizeRole } from "./roles";

export function getDashboardHero(role, isSuperAdmin) {
  const normalized = normalizeRole(role);

  if (isAdminRole(role, isSuperAdmin)) {
    return {
      title: "Admin Dashboard",
      intro: "Manage your full system operations from one place.",
    };
  }

  const heroes = {
    [ROLES.ENTREPRENEUR]: {
      title: "Entrepreneur Dashboard",
      intro: "Track your business opportunities, mentor connections, and funding options.",
    },
    [ROLES.VENDOR]: {
      title: "Vendor Dashboard",
      intro: "Oversee your vendor performance and customer interactions.",
    },
    [ROLES.MENTOR]: {
      title: "Mentor Dashboard",
      intro: "Manage your sessions, mentees, and mentorship requests.",
    },
    [ROLES.MARKETING]: {
      title: "Marketing Dashboard",
      intro: "Manage your campaigns, pricing, and client visibility.",
    },
    [ROLES.COURIER]: {
      title: "Courier Dashboard",
      intro: "Manage deliveries, pricing, and customer ratings.",
    },
  };

  return heroes[normalized] ?? {
    title: "User Dashboard",
    intro: "Access your personal dashboard, profile, and resources.",
  };
}

function fmt(value, fallback = "0") {
  if (value === null || value === undefined)
  {
    return fallback;
  }
  if (typeof value === "number")
  {
    return value.toLocaleString();
  }
  return String(value);
}

export function getStatCards(role, isSuperAdmin, stats) {
  const normalized = normalizeRole(role);
  const s = stats ?? {};

  if (isAdminRole(role, isSuperAdmin)) {
    return [
      { icon: "👥", title: "Active Users", value: fmt(s.activeUsers ?? s.totalUsers), subtitle: "Active accounts in database" },
      { icon: "🛂", title: "Pending Verifications", value: fmt(s.pendingVerifications), subtitle: "Awaiting admin review" },
      { icon: "✅", title: "Verified Providers", value: fmt(s.verifiedProviders), subtitle: "Live marketplace profiles" },
      { icon: "📅", title: "Mentor Bookings", value: fmt(s.totalBookings), subtitle: "Total platform bookings" },
    ];
  }

  const cardsByRole = {
    [ROLES.ENTREPRENEUR]: [
      { icon: "📅", title: "My Bookings", value: fmt(s.myBookings), subtitle: "Mentor sessions booked" },
      { icon: "🎓", title: "Available Mentors", value: fmt(s.availableMentors), subtitle: "Verified mentors" },
      { icon: "🏪", title: "Available Vendors", value: fmt(s.availableVendors), subtitle: "Verified vendors" },
      { icon: "🔖", title: "Saved Favorites", value: fmt(s.favoritesCount), subtitle: "Bookmarked providers" },
    ],
    [ROLES.VENDOR]: [
      { icon: "⭐", title: "Shop Rating", value: fmt(s.averageRating, "—"), subtitle: "Customer feedback" },
      { icon: "💰", title: "Service Listings", value: fmt(s.serviceListings ?? s.myServices), subtitle: "Active pricing items" },
      { icon: "🔖", title: "Bookmarks", value: fmt(s.bookmarksReceived ?? s.favoritesCount), subtitle: "Saved by users" },
      { icon: "📬", title: "Notifications", value: fmt(s.unreadNotifications), subtitle: "Unread updates" },
    ],
    [ROLES.MENTOR]: [
      { icon: "⏳", title: "Pending Bookings", value: fmt(s.pendingBookings), subtitle: "Awaiting confirmation" },
      { icon: "✅", title: "Completed Sessions", value: fmt(s.completedSessions), subtitle: "Finished sessions" },
      { icon: "💼", title: "My Services", value: fmt(s.myServices), subtitle: "Active offerings" },
      { icon: "⭐", title: "Mentor Rating", value: fmt(s.averageRating, "—"), subtitle: "Average feedback" },
    ],
    [ROLES.MARKETING]: [
      { icon: "📣", title: "Campaigns", value: fmt(s.serviceListings ?? s.myServices), subtitle: "Listed services" },
      { icon: "⭐", title: "Rating", value: fmt(s.averageRating, "—"), subtitle: "Client feedback" },
      { icon: "🔖", title: "Favorites", value: fmt(s.favoritesReceived ?? s.favoritesCount), subtitle: "Saved by users" },
      { icon: "📬", title: "Notifications", value: fmt(s.unreadNotifications), subtitle: "Unread updates" },
    ],
    [ROLES.COURIER]: [
      { icon: "⭐", title: "Rating", value: fmt(s.averageRating, "—"), subtitle: "Customer feedback" },
      { icon: "💰", title: "Pricing Plans", value: fmt(s.serviceListings ?? s.myServices), subtitle: "Active rates" },
      { icon: "🔖", title: "Bookmarks", value: fmt(s.bookmarksReceived ?? s.favoritesCount), subtitle: "Saved by users" },
      { icon: "📬", title: "Notifications", value: fmt(s.unreadNotifications), subtitle: "Unread updates" },
    ],
  };

  return cardsByRole[normalized] ?? [
    { icon: "👤", title: "Profile Completeness", value: `${fmt(s.profileCompleteness, 0)}%`, subtitle: "Update your details" },
    { icon: "🔎", title: "Connections", value: fmt(s.connections), subtitle: "Find mentors/vendors" },
    { icon: "📬", title: "Notifications", value: fmt(s.unreadNotifications), subtitle: "Unread updates" },
    { icon: "⚙️", title: "Actions", value: fmt(s.pendingTasks), subtitle: "Pending tasks" },
  ];
}

export function getActionCards(role) {
  const normalized = normalizeRole(role);

  const cardsByRole = {
    [ROLES.ENTREPRENEUR]: [
      { icon: "💼", title: "Complete Profile", desc: "Complete profile to become verified.", action: "Complete", path: "/profile/settings" },
      { icon: "🧩", title: "Discover Services", desc: "Browse Marketing and Courier packages.", action: "Browse", path: "/marketplace/services" },
      { icon: "⚖️", title: "Compare Services", desc: "Compare up to 3 packages side by side.", action: "Compare", path: "/marketplace/compare" },
      { icon: "🎓", title: "Find a Mentor", desc: "Connect with mentors for guidance.", action: "Browse Mentors", path: "/find/mentors" },
      { icon: "🏪", title: "Find Vendors", desc: "Source vendors for your needs.", action: "Browse Vendors", path: "/find/vendors" },
    ],
    [ROLES.VENDOR]: [
      { icon: "📦", title: "My Products", desc: "View drafts, pending, and live listings.", action: "Open", path: "/products/manage" },
      { icon: "➕", title: "Add Product", desc: "Create a new product for your store.", action: "Create", path: "/products/new" },
      { icon: "🛒", title: "Marketplace", desc: "Manage inventory and browse the catalog.", action: "Open", path: "/marketplace" },
      { icon: "🛂", title: "Get Verified", desc: "Upload CNIC and NTN for admin approval.", action: "Verify", path: "/profile/settings" },
    ],
    [ROLES.MENTOR]: [
      { icon: "📅", title: "Upcoming Sessions", desc: "Prepare for your next mentee calls.", action: "View Sessions", path: "/mentor/book" },
      { icon: "💼", title: "Gig Profile", desc: "Update your public mentor profile.", action: "Edit", path: "/profile/settings" },
      { icon: "💰", title: "Set Pricing", desc: "List your mentorship packages.", action: "Pricing", path: "/profile/pricing" },
    ],
    [ROLES.MARKETING]: [
      { icon: "📣", title: "Gig Profile", desc: "Showcase your marketing services.", action: "Edit", path: "/profile/settings" },
      { icon: "💰", title: "Service Pricing", desc: "Add campaign and service rates.", action: "Pricing", path: "/profile/pricing" },
      { icon: "🔎", title: "Get Discovered", desc: "Appear in entrepreneur searches.", action: "Discover", path: "/find/marketing" },
    ],
    [ROLES.COURIER]: [
      { icon: "🚚", title: "Delivery Profile", desc: "Update coverage and fleet details.", action: "Edit", path: "/profile/settings" },
      { icon: "💰", title: "Rate Cards", desc: "Publish delivery pricing.", action: "Pricing", path: "/profile/pricing" },
      { icon: "⭐", title: "Build Rating", desc: "Complete verification to get verified badge.", action: "Verify", path: "/profile/settings" },
    ],
  };

  return cardsByRole[normalized] ?? [
    { icon: "👤", title: "Edit Profile", desc: "Keep your profile up to date.", action: "Edit", path: "/profile" },
    { icon: "🔎", title: "Find Mentors", desc: "Search mentor matches.", action: "Browse", path: "/find/mentors" },
    { icon: "🏪", title: "Explore Vendors", desc: "Find the right vendors for your needs.", action: "Explore", path: "/find/vendors" },
  ];
}
