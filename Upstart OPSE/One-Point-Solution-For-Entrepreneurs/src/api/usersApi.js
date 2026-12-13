import API from "./api";
import { mapAdminUser, normalizeList } from "./apiUtils";
import { fetchAdminUsers } from "./adminApi";

/** Authenticated user browse (vendor networking, etc.) */
export async function fetchUsers(params = {}) {
  const response = await API.get("/users", { params });
  return normalizeList(response.data).map(mapAdminUser);
}

export async function fetchUserById(id) {
  const response = await API.get(`/users/${id}`);
  return response.data;
}

export { fetchAdminUsers };
