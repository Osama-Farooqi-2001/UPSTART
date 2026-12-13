import React, { useState, useEffect, useCallback } from "react";
import PageHeader from "../../components/common/PageHeader";
import SmartSearchInput from "../../components/search/SmartSearchInput";
import ConnectButton from "../../components/connections/ConnectButton";
import VerifiedBadge from "../../../src/components/ui/VerifiedBadge";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";
import { fetchUsers } from "../../../src/api/usersApi";
import { universalSearch, useSearchDebounceMs } from "../../../src/api/universalSearchApi";
import { startConversation } from "../../../src/api/messagesApi";
import { getApiErrorMessage } from "../../../src/api/authApi";
import useDebouncedValue from "../../../src/hooks/useDebouncedValue";
import { useDashboardNavigationContext } from "../../context/DashboardNavigationContext";
import { VIEW_KEYS } from "../../constants/views";

function initialsFor(user) {
  const name = user.displayName ?? user.username ?? "?";
  const parts = String(name).trim().split(/\s+/);
  if (parts.length >= 2) {
    return (parts[0][0] + parts[1][0]).toUpperCase();
  }
  return (name[0] ?? "?").toUpperCase();
}

function mapHitToUser(hit) {
  const entityType = String(hit.entityType ?? hit.EntityType ?? "user").toLowerCase();
  const role =
    entityType === "user"
      ? hit.category ?? hit.Category ?? "member"
      : entityType;
  return {
    id: hit.id ?? hit.Id,
    userId: hit.id ?? hit.Id,
    displayName: hit.title ?? hit.Title,
    username: hit.subtitle ?? hit.Subtitle,
    role,
    category: hit.category ?? hit.Category,
    domain: undefined,
    specialization: hit.description ?? hit.Description,
    profileImageUrl: hit.imageUrl ?? hit.ImageUrl,
    isVerified: false,
    matchReasons: hit.matchReasons ?? hit.MatchReasons ?? [],
  };
}

function UserDirectoryCard({ user, currentUserRole, onViewProfile, onMessage }) {
  const imageUrl = resolveMediaUrl(user.profileImageUrl);
  const tags = [
    user.specialization,
    user.category,
    user.domain,
    ...(user.tags ?? []),
  ].filter(Boolean);

  return (
    <article className="flex flex-col rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-blue-200 hover:shadow-md">
      <div className="flex items-start gap-4">
        <div className="relative shrink-0">
          {imageUrl ? (
            <img
              src={imageUrl}
              alt=""
              className="h-14 w-14 rounded-full border border-slate-200 object-cover"
            />
          ) : (
            <div className="flex h-14 w-14 items-center justify-center rounded-full border border-blue-100 bg-gradient-to-br from-blue-50 to-slate-100 text-lg font-bold text-blue-800">
              {initialsFor(user)}
            </div>
          )}
          {user.isVerified && (
            <span className="absolute -bottom-0.5 -right-0.5 rounded-full bg-white p-0.5 shadow ring-1 ring-slate-200">
              <VerifiedBadge isVerified size="sm" />
            </span>
          )}
        </div>
        <div className="min-w-0 flex-1">
          <h3 className="truncate font-semibold text-slate-900">
            {user.displayName ?? user.username}
          </h3>
          <span className="mt-1 inline-block rounded-full bg-blue-50 px-2.5 py-0.5 text-xs font-semibold capitalize text-blue-800">
            {user.role ?? "member"}
          </span>
          {user.email && (
            <p className="mt-2 truncate text-sm text-slate-500">{user.email}</p>
          )}
        </div>
      </div>

      {tags.length > 0 && (
        <div className="mt-4 flex flex-wrap gap-1.5">
          {tags.slice(0, 4).map((tag) => (
            <span
              key={tag}
              className="rounded-md bg-slate-100 px-2 py-0.5 text-[11px] font-medium text-slate-600"
            >
              {tag}
            </span>
          ))}
        </div>
      )}

      <div className="mt-5 grid grid-cols-1 gap-2 sm:grid-cols-3">
        <button
          type="button"
          onClick={() => onMessage(user)}
          className="rounded-xl border border-slate-200 px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
        >
          Message
        </button>
        <button
          type="button"
          onClick={() => onViewProfile(user)}
          className="rounded-xl border border-blue-200 bg-blue-50 px-3 py-2 text-sm font-semibold text-blue-800 hover:bg-blue-100"
        >
          View Profile
        </button>
        <ConnectButton
          provider={user}
          currentUserRole={currentUserRole}
          className="sm:col-span-1"
        />
      </div>
    </article>
  );
}

export default function FindUsersView({ currentUserRole }) {
  const { navigateToView } = useDashboardNavigationContext();
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [roleFilter, setRoleFilter] = useState("all");
  const [search, setSearch] = useState("");
  const [actionError, setActionError] = useState("");
  const debounceMs = useSearchDebounceMs();
  const debouncedSearch = useDebouncedValue(search, debounceMs);

  useEffect(() => {
    let cancelled = false;
    const q = String(debouncedSearch || "").trim();

    setLoading(true);
    const load = async () => {
      try {
        if (q.length >= 2) {
          const types =
            roleFilter === "all"
              ? "user,mentor,vendor,marketing,courier"
              : `user,${roleFilter}`;
          const result = await universalSearch({
            query: q,
            types,
            role: roleFilter === "all" ? "" : roleFilter,
            take: 100,
          });
          if (!cancelled) {
            setUsers((result.hits ?? []).map(mapHitToUser));
          }
          return;
        }

        const directory = await fetchUsers();
        if (!cancelled) {
          setUsers(directory);
        }
      } catch {
        if (!cancelled) setUsers([]);
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    load();
    return () => {
      cancelled = true;
    };
  }, [debouncedSearch, roleFilter]);

  const filtered = users.filter((user) => {
    if (String(debouncedSearch || "").trim().length >= 2) {
      // Server already ranked; only apply role filter if browsing mixed types.
      if (roleFilter === "all") return true;
      return (user.role ?? "").toLowerCase() === roleFilter;
    }
    const role = (user.role ?? "").toLowerCase();
    return roleFilter === "all" || role === roleFilter;
  });

  const onViewProfile = useCallback(
    (user) => {
      const userId = user.userId ?? user.id;
      navigateToView(VIEW_KEYS.PUBLIC_PROFILE, { userId });
    },
    [navigateToView]
  );

  const onMessage = useCallback(
    async (user) => {
      setActionError("");
      const otherUserId = user.userId ?? user.id;
      try {
        const { conversation } = await startConversation({ otherUserId });
        navigateToView(VIEW_KEYS.MESSAGES, {
          conversationId: conversation?.id ?? "",
        });
      } catch (err) {
        setActionError(getApiErrorMessage(err, "Unable to start conversation."));
        navigateToView(VIEW_KEYS.MESSAGES, { otherUserId });
      }
    },
    [navigateToView]
  );

  return (
    <>
      <PageHeader
        title="Discover Users"
        icon="👥"
        subtitle="Browse verified professionals and entrepreneurs — connect, message, or view profiles."
      />
      <div className="mb-6 flex flex-wrap gap-3">
        <SmartSearchInput
          value={search}
          onChange={setSearch}
          placeholder="Search name, city, category, domain, business…"
          types="user,mentor,vendor,marketing,courier"
          className="min-w-[240px] flex-1"
        />
        <select
          value={roleFilter}
          onChange={(e) => setRoleFilter(e.target.value)}
          className="rounded-xl border border-slate-300 px-4 py-2"
        >
          <option value="all">All roles</option>
          <option value="entrepreneur">Entrepreneurs</option>
          <option value="mentor">Mentors</option>
          <option value="vendor">Vendors</option>
          <option value="marketing">Marketing</option>
          <option value="courier">Couriers</option>
        </select>
      </div>

      {actionError && (
        <p className="mb-4 text-sm text-red-600">{actionError}</p>
      )}

      {loading ? (
        <div className="py-12 text-center text-slate-500">Loading directory…</div>
      ) : (
        <div className="grid gap-5 sm:grid-cols-2 xl:grid-cols-3">
          {filtered.map((user) => (
            <UserDirectoryCard
              key={user.id ?? user.userId}
              user={user}
              currentUserRole={currentUserRole}
              onViewProfile={onViewProfile}
              onMessage={onMessage}
            />
          ))}
          {filtered.length === 0 && (
            <div className="col-span-full rounded-xl border border-dashed border-slate-300 py-12 text-center text-slate-500">
              No users match your filters.
            </div>
          )}
        </div>
      )}
    </>
  );
}
