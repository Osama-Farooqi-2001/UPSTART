import API from "./api";
import { mapProviderCard, normalizeList, roleToApiRole } from "./apiUtils";

function mapSearchResults(data) {
  return normalizeList(data).map(mapProviderCard);
}

export async function searchServices({ query = "", type = "", category = "", domain = "" } = {}) {
  const response = await API.get("/search/providers", {
    params: {
      q: query,
      role: type ? roleToApiRole(type) : "",
      category,
      domain,
    },
  });
  return mapSearchResults(response.data);
}

export async function searchAutocomplete(query, type = "", category = "", domain = "") {
  // Prefer universal suggest (Smart Search Engine); fall back to legacy autocomplete shape.
  try {
    const response = await API.get("/search/suggest", {
      params: {
        q: query,
        types: type
          ? [roleToApiRole(type).toLowerCase(), "service", "category"].join(",")
          : "vendor,mentor,marketing,courier,service,category",
        role: type ? roleToApiRole(type) : "",
        category,
        domain,
      },
    });
    const rows = normalizeList(response.data?.results ?? response.data);
    if (rows.length) {
      return rows.map((r) => ({
        ...r,
        label: r.label ?? r.Label,
        userId: r.id ?? r.Id ?? r.userId,
        displayName: r.label ?? r.Label,
        matchType: r.entityType ?? r.EntityType ?? "provider",
      }));
    }
  } catch {
    /* fall through */
  }

  const response = await API.get("/search/autocomplete", {
    params: {
      q: query,
      role: type ? roleToApiRole(type) : "",
      category,
      domain,
    },
  });
  return normalizeList(response.data?.results ?? response.data);
}

export async function fetchSearchFilters(role = "") {
  const response = await API.get("/search/filters", {
    params: role ? { role: roleToApiRole(role) } : {},
  });
  return response.data ?? { categories: [], domains: [], roles: [] };
}
