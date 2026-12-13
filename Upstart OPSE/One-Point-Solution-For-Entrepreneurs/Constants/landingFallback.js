/** Shown when API is down or no providers in DB yet — keeps landing carousels visible. */
export const FALLBACK_MENTORS = [
  {
    id: "demo-mentor-1",
    name: "Sara Ahmed",
    role: "E-commerce Strategist",
    company: "Upstart Advisory",
    location: "Karachi",
    specialty: "Operations",
    bio: "Helps D2C brands scale fulfillment and supplier negotiations.",
    tags: ["logistics", "sourcing"],
    isVerified: true,
  },
  {
    id: "demo-mentor-2",
    name: "Omar Raza",
    role: "Retail Mentor",
    company: "Upstart Advisory",
    location: "Lahore",
    specialty: "Growth",
    bio: "Guides founders on catalog expansion and B2B partnerships.",
    tags: ["retail", "B2B"],
    isVerified: true,
  },
];

/** Kept empty so landing never injects predefined marketplace vendors/products. */
export const FALLBACK_VENDORS = [];
