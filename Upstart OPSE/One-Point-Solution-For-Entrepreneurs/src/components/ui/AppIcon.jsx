import React from "react";
import {
  LayoutDashboard,
  Users,
  Bell,
  GraduationCap,
  Building2,
  TrendingUp,
  User,
  Calendar,
  Briefcase,
  Megaphone,
  Rocket,
  Store,
  Crown,
  Package,
  Truck,
  Search,
  Handshake,
  Bookmark,
  ShieldCheck,
  CircleCheck,
  Star,
  CircleDollarSign,
  Mail,
  Clock,
  Settings,
  Shield,
  BadgeCheck,
  MapPin,
  Phone,
  Heart,
  Lock,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  LogOut,
  Menu,
  X,
  Eye,
  EyeOff,
  Plus,
  Send,
  FileText,
  Inbox,
} from "lucide-react";

/** Canonical Lucide icons keyed by kebab-case name. */
const ICONS = {
  "layout-dashboard": LayoutDashboard,
  users: Users,
  bell: Bell,
  "graduation-cap": GraduationCap,
  "building-2": Building2,
  "trending-up": TrendingUp,
  user: User,
  calendar: Calendar,
  briefcase: Briefcase,
  megaphone: Megaphone,
  rocket: Rocket,
  store: Store,
  crown: Crown,
  package: Package,
  truck: Truck,
  search: Search,
  handshake: Handshake,
  bookmark: Bookmark,
  "shield-check": ShieldCheck,
  "circle-check": CircleCheck,
  star: Star,
  "circle-dollar-sign": CircleDollarSign,
  mail: Mail,
  clock: Clock,
  settings: Settings,
  shield: Shield,
  "badge-check": BadgeCheck,
  "map-pin": MapPin,
  phone: Phone,
  heart: Heart,
  lock: Lock,
  "chevron-down": ChevronDown,
  "chevron-left": ChevronLeft,
  "chevron-right": ChevronRight,
  "log-out": LogOut,
  menu: Menu,
  x: X,
  eye: Eye,
  "eye-off": EyeOff,
  plus: Plus,
  send: Send,
  "file-text": FileText,
  inbox: Inbox,
};

/** Legacy emoji → Lucide name (keeps older call sites working). */
const EMOJI_TO_NAME = {
  "📊": "layout-dashboard",
  "👥": "users",
  "🔔": "bell",
  "🎓": "graduation-cap",
  "🏬": "building-2",
  "📈": "trending-up",
  "👤": "user",
  "🗓️": "calendar",
  "📅": "calendar",
  "💼": "briefcase",
  "📣": "megaphone",
  "📢": "megaphone",
  "🚀": "rocket",
  "🏪": "store",
  "👑": "crown",
  "📦": "package",
  "🚚": "truck",
  "🔎": "search",
  "🤝": "handshake",
  "🔖": "bookmark",
  "🛂": "shield-check",
  "✅": "circle-check",
  "⭐": "star",
  "💰": "circle-dollar-sign",
  "📬": "mail",
  "⏳": "clock",
  "⚙️": "settings",
  "🛡️": "shield",
  "📍": "map-pin",
  "📞": "phone",
  "✉️": "mail",
  "❤️": "heart",
};

const SIZE_MAP = {
  xs: 14,
  sm: 16,
  md: 20,
  lg: 24,
  xl: 28,
  "2xl": 32,
};

function resolveName(name) {
  if (!name)
  {
    return null;
  }
  if (typeof name !== "string")
  {
    return null;
  }
  if (ICONS[name])
  {
    return name;
  }
  if (EMOJI_TO_NAME[name])
  {
    return EMOJI_TO_NAME[name];
  }
  const kebab = name
    .replace(/([a-z0-9])([A-Z])/g, "$1-$2")
    .replace(/\s+/g, "-")
    .toLowerCase();
  return ICONS[kebab] ? kebab : null;
}

/**
 * Professional Lucide icon for Upstart UI.
 * Accepts kebab-case names (`users`) or legacy emoji (`👥`).
 */
export default function AppIcon({
  name,
  size = "md",
  className = "",
  strokeWidth = 1.75,
  absoluteStrokeWidth = false,
  ...props
}) {
  const key = resolveName(name);
  const Icon = key ? ICONS[key] : User;
  const px = typeof size === "number" ? size : SIZE_MAP[size] ?? SIZE_MAP.md;

  return (
    <Icon
      size={px}
      strokeWidth={strokeWidth}
      absoluteStrokeWidth={absoluteStrokeWidth}
      className={`shrink-0 ${className}`}
      aria-hidden={props["aria-label"] ? undefined : true}
      {...props}
    />
  );
}

export { ICONS, EMOJI_TO_NAME, resolveName };
