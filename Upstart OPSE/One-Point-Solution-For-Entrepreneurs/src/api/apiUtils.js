/** Backend role strings stored in SETUP_ROLES_MASTER / SETUP_PLATFORM_MASTER */
export const API_ROLE = {
  ADMIN: "Admin",
  ENTREPRENEUR: "Entrepreneur",
  MENTOR: "Mentor",
  VENDOR: "Vendor",
  MARKETING: "Marketing",
  COURIER: "Courier",
};

export function normalizeList(data) {
  if (Array.isArray(data))
  {
    return data;
  }
  if (!data || typeof data !== "object")
  {
    return [];
  }
  return data.items ?? data.results ?? data.$values ?? data.data ?? [];
}

/** Map any casing / legacy misspelling to frontend route keys (lowercase). */
export function normalizeApiRole(role) {
  const value = String(role ?? "").trim().toLowerCase();
  if (value === "entrepreneure" || value === "entrepreneur")
  {
    return "entrepreneur";
  }
  if (value === "markerting" || value === "marketing")
  {
    return "marketing";
  }
  if (value === "courior" || value === "courier")
  {
    return "courier";
  }
  if (value === "admin")
  {
    return "admin";
  }
  if (value === "mentor")
  {
    return "mentor";
  }
  if (value === "vendor")
  {
    return "vendor";
  }
  return value;
}

/** Frontend label → canonical API role for create/filter payloads */
export function roleToApiRole(role) {
  const value = String(role ?? "").trim().toLowerCase();
  const map = {
    entrepreneur: API_ROLE.ENTREPRENEUR,
    entrepreneure: API_ROLE.ENTREPRENEUR,
    admin: API_ROLE.ADMIN,
    mentor: API_ROLE.MENTOR,
    vendor: API_ROLE.VENDOR,
    marketing: API_ROLE.MARKETING,
    markerting: API_ROLE.MARKETING,
    courier: API_ROLE.COURIER,
    courior: API_ROLE.COURIER,
    user: API_ROLE.ENTREPRENEUR,
  };
  return map[value] ?? role;
}

export function mapAdminUser(dto = {}) {
  const userId = dto.userId ?? dto.id;
  const verified =
    dto.isVerified === true ||
    String(dto.verificationStatus ?? "").toLowerCase() === "verified";
  return {
    id: userId,
    userId,
    username: dto.userName ?? dto.username,
    displayName: dto.displayName ?? dto.userName,
    email: dto.email,
    role: normalizeApiRole(dto.role) || dto.role,
    isVerified: verified,
    isProfileComplete: dto.isProfileComplete,
    verificationStatus: dto.verificationStatus,
    profileImageUrl: dto.profileImageUrl ?? dto.avatarUrl,
    status: dto.verificationStatus ?? (verified ? "Verified" : "Pending"),
  };
}

export function mapVerificationItem(dto = {}) {
  const userId = dto.userId ?? dto.id;
  return {
    ...dto,
    id: userId,
    userId,
    username: dto.userName ?? dto.username,
    displayName: dto.userName ?? dto.displayName,
    role: normalizeApiRole(dto.role) || dto.role,
    status: dto.verificationStatus ?? dto.status,
  };
}

export function mapBooking(dto = {}) {
  const scheduled = dto.scheduledAt ? new Date(dto.scheduledAt) : null;
  const counterpartName =
    dto.counterpartName ??
    dto.mentorName ??
    dto.mentorUserName ??
    dto.mentorDisplayName ??
    dto.menteeName ??
    null;
  return {
    ...dto,
    id: dto.id ?? dto.bookingId,
    counterpartName,
    mentorName: counterpartName,
    date: scheduled
      ? scheduled.toLocaleDateString()
      : dto.date,
    time: scheduled
      ? scheduled.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })
      : dto.time,
    status: dto.status,
    paymentStatus: dto.paymentStatus ?? dto.orderPaymentStatus ?? null,
    orderId: dto.orderId ?? dto.checkout?.orderId ?? null,
  };
}

export function mapProviderCard(dto = {}) {
  const role = normalizeApiRole(dto.role);
  return {
    id: dto.userId,
    userId: dto.userId,
    username: dto.userName,
    displayName: dto.displayName,
    name: dto.displayName,
    role,
    targetType: role,
    headline: dto.tagline,
    tagline: dto.tagline,
    bio: dto.about ?? dto.tagline,
    category: dto.category,
    domain: dto.domain,
    rating: dto.averageRating,
    averageRating: dto.averageRating,
    reviewCount: dto.reviewCount,
    startingPrice: dto.minPrice,
    minPrice: dto.minPrice,
    hourlyRate: dto.minPrice,
    price: dto.minPrice,
    verified: dto.isVerified,
    isVerified: dto.isVerified,
    isBookmarked: dto.isBookmarked,
    connectionStatus: dto.connectionStatus ?? "None",
    profileImageUrl: dto.profileImageUrl,
    coverImageUrl: dto.coverImageUrl,
    city: dto.city,
    country: dto.country,
    location: [dto.city, dto.country].filter(Boolean).join(", ") || "Karachi",
    matchReasons: dto.matchReasons ?? [],
    listings: dto.listings ?? dto.services ?? [],
    matchedListings: dto.matchedListings ?? dto.matchedServices ?? [],
    services: dto.services ?? dto.listings ?? [],
    matchedServices: dto.matchedServices ?? dto.matchedListings ?? [],
  };
}

/** Landing marketplace slider card shape */
export function mapProviderToMarketplaceCard(dto) {
  const card = mapProviderCard(dto);
  return {
    id: card.userId ?? card.id,
    userId: card.userId,
    company: card.displayName ?? card.username ?? "Vendor",
    category: card.category ?? "General",
    location: card.location ?? "Karachi",
    moq: dto.minOrderValue ? String(dto.minOrderValue) : card.minPrice ? `From PKR ${card.minPrice}` : "Contact",
    manager: card.username ?? "Vendor",
    description: card.bio ?? card.tagline ?? "",
    tags: card.matchReasons?.length ? card.matchReasons : [card.domain, card.category].filter(Boolean),
    isVerified: card.isVerified ?? dto.isVerified,
    profileImageUrl: card.profileImageUrl,
  };
}

/** Landing mentors slider card shape */
export function mapProviderToMentorCard(dto) {
  const card = mapProviderCard(dto);
  return {
    id: card.userId ?? card.id,
    userId: card.userId,
    name: card.displayName ?? card.username ?? "Mentor",
    role: card.headline ?? "Industry Mentor",
    company: dto.industriesServed ?? card.domain ?? "Upstart",
    experience: dto.sessionDurationMin ? `${dto.sessionDurationMin} min sessions` : "Verified",
    location: card.location ?? "Karachi",
    specialty: card.category ?? card.domain ?? "Advisory",
    bio: card.bio ?? "",
    tags: card.expertiseAreas ?? card.matchReasons ?? [card.category, card.domain].filter(Boolean),
    isVerified: card.isVerified ?? dto.isVerified,
    profileImageUrl: card.profileImageUrl,
  };
}

export function mapBookmarkItem(dto = {}) {
  const role = normalizeApiRole(dto.role);
  const verified =
    dto.isVerified === true ||
    String(dto.verificationStatus ?? "").toLowerCase() === "verified";
  return {
    id: dto.bookmarkId,
    bookmarkId: dto.bookmarkId,
    targetUserId: dto.userId,
    userId: dto.userId,
    targetType: role,
    role,
    displayName: dto.displayName,
    category: dto.category,
    domain: dto.domain,
    averageRating: dto.averageRating,
    minPrice: dto.minPrice,
    profileImageUrl: dto.profileImageUrl,
    tagline: dto.tagline,
    bookmarkedAt: dto.bookmarkedAt,
    isVerified: verified,
  };
}

export function mapProviderDetail(dto = {}) {
  const card = mapProviderCard(dto);
  const listings = (dto.listings ?? []).map(mapListingItem);

  return {
    ...card,
    bio: dto.about ?? dto.tagline,
    about: dto.about,
    verificationStatus: dto.verificationStatus,
    hourlyRate: dto.hourlyRate ?? dto.minPrice,
    expertiseAreas: dto.expertiseAreas,
    industriesServed: dto.industriesServed,
    languages: dto.languages,
    availabilityNotes: dto.availabilityNotes,
    linkedInUrl: dto.linkedInUrl,
    ntnNumber: dto.ntnNumber,
    minOrderValue: dto.minOrderValue,
    productTypes: dto.productTypes,
    deliveryAreas: dto.deliveryAreas,
    returnPolicy: dto.returnPolicy,
    websiteUrl: dto.websiteUrl,
    portfolioUrl: dto.portfolioUrl,
    startingPrice: dto.startingPrice ?? dto.minPrice,
    marketingChannels: dto.marketingChannels,
    campaignTypes: dto.campaignTypes,
    targetIndustries: dto.targetIndustries,
    baseDeliveryFee: dto.baseDeliveryFee,
    coverageCities: dto.coverageCities,
    coverageAreas: dto.coverageAreas,
    vehicleType: dto.vehicleType,
    maxWeightKg: dto.maxWeightKg,
    sameDayAvailable: dto.sameDayAvailable,
    sessionDurationMin: dto.sessionDurationMin,
    pricing: listings,
    services: listings,
    listings,
  };
}

export function mapListingItem(item = {}) {
  return {
    id: item.id,
    title: item.title,
    description: item.description,
    category: item.category,
    domain: item.domain,
    price: item.price,
    unit: item.priceUnit,
    priceUnit: item.priceUnit,
    deliveryDays: item.deliveryDays,
    sessionMinutes: item.sessionMinutes,
    estimatedHours: item.estimatedHours,
    pricingTiers: Array.isArray(item.pricingTiers)
      ? item.pricingTiers.map((t) => ({
          tierName: t.tierName ?? t.name ?? "",
          price: t.price ?? 0,
          deliveryDays: t.deliveryDays ?? 0,
          features: Array.isArray(t.features) ? t.features : [],
        }))
      : [],
  };
}

/** Combine date (YYYY-MM-DD) + time label into ISO scheduledAt */
export function buildScheduledAt(dateStr, timeLabel) {
  if (!dateStr)
  {
    return new Date().toISOString();
  }
  const match = String(timeLabel).match(/(\d{1,2}):(\d{2})\s*(AM|PM)?/i);
  let hours = match ? parseInt(match[1], 10) : 9;
  const minutes = match ? parseInt(match[2], 10) : 0;
  const meridiem = match?.[3]?.toUpperCase();
  if (meridiem === "PM" && hours < 12)
  {
    hours += 12;
  }
  if (meridiem === "AM" && hours === 12)
  {
    hours = 0;
  }
  const d = new Date(`${dateStr}T00:00:00`);
  d.setHours(hours, minutes, 0, 0);
  return d.toISOString();
}
