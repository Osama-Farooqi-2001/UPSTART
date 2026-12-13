import API from "./api";

function extractStats(payload) {
  if (!payload || typeof payload !== "object") return {};
  return payload.stats?.stats ?? payload.stats ?? {};
}

export async function fetchDashboardMe() {
  const response = await API.get("/dashboard/me");
  const data = response.data ?? {};
  return {
    ...data,
    stats: extractStats(data),
  };
}

export async function fetchDashboardStats() {
  const data = await fetchDashboardMe();
  return data.stats ?? {};
}
