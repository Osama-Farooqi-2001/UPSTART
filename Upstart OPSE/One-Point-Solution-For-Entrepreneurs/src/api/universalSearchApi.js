import API from "./api";
import { normalizeList } from "./apiUtils";

/**
 * Central Smart Search API — all future search UIs should call these helpers
 * instead of inventing module-local keyword filters.
 */

export async function universalSearch({
  query = "",
  types = "",
  role = "",
  category = "",
  domain = "",
  categoryId,
  take = 50,
  skip = 0,
} = {}) {
  const response = await API.get("/search/universal", {
    params: {
      q: query,
      types: Array.isArray(types) ? types.join(",") : types,
      role,
      category,
      domain,
      categoryId,
      take,
      skip,
    },
  });
  const data = response.data ?? {};
  return {
    query: data.query ?? query,
    total: data.total ?? 0,
    count: data.count ?? 0,
    hits: normalizeList(data.hits ?? data.Hits),
    suggestions: normalizeList(data.suggestions ?? data.Suggestions),
    noResultsMessage:
      data.noResultsMessage ??
      data.NoResultsMessage ??
      (Number(data.total ?? 0) === 0 && String(query || "").trim()
        ? "No matching results found. Try different keywords or check your spelling."
        : null),
  };
}

export async function universalSuggest({
  query = "",
  types = "",
  role = "",
  category = "",
  domain = "",
} = {}) {
  if (!String(query || "").trim() || String(query).trim().length < 2) {
    return [];
  }
  const response = await API.get("/search/suggest", {
    params: {
      q: query,
      types: Array.isArray(types) ? types.join(",") : types,
      role,
      category,
      domain,
    },
  });
  return normalizeList(response.data?.results ?? response.data);
}

export function useSearchDebounceMs() {
  return 300;
}
