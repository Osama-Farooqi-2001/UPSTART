import API from "./api";
import {
  mapProviderCard,
  mapProviderDetail,
  mapListingItem,
  normalizeList,
  roleToApiRole,
} from "./apiUtils";

export async function fetchProviderDetail(userId) {
  const response = await API.get(`/providers/${userId}`);
  return mapProviderDetail(response.data);
}

export async function fetchProviderListings(userId) {
  const response = await API.get(`/providers/${userId}/listings`);
  const data = response.data;
  const raw = data?.listings ?? data;
  return normalizeList(raw).map(mapListingItem);
}

export async function browseProviders({ role = "", category = "", domain = "" } = {}) {
  const response = await API.get("/providers/browse", {
    params: {
      role: role ? roleToApiRole(role) : "",
      category,
      domain,
    },
  });
  return normalizeList(response.data).map(mapProviderCard);
}
