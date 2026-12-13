import API from "./api";
import { mapBookmarkItem, normalizeList, roleToApiRole } from "./apiUtils";

export async function fetchBookmarks(role = "") {
  const response = await API.get("/bookmarks", {
    params: role ? { role: roleToApiRole(role) } : {},
  });
  return normalizeList(response.data).map(mapBookmarkItem);
}

export async function toggleBookmark(providerUserId) {
  const response = await API.post(`/bookmarks/${providerUserId}`);
  return response.data;
}

export async function checkBookmark(providerUserId) {
  const response = await API.get(`/bookmarks/check/${providerUserId}`);
  return Boolean(response.data?.isBookmarked ?? response.data);
}
