import axios from "axios";
import { skipsProfileCompletion } from "../utils/dashboardUtils";
import {
  beginBusyRequest,
  endBusyRequest,
} from "../busy/busyController";

const apiRoot = import.meta.env.VITE_API_URL
  ? `${String(import.meta.env.VITE_API_URL).replace(/\/$/, "")}/api`
  : "/api";

const API = axios.create({
  baseURL: apiRoot,
  timeout: 30000,
  headers: {
    "Content-Type": "application/json",
  },
});

function shouldTrackBusy(config) {
  if (!config || config.skipBusy === true) {
    return false;
  }
  // Opt out background probes / silent polls via URL allowlist.
  const url = String(config.url || "");
  if (url.includes("/test") || url.includes("/notifications/unread-count")) {
    return false;
  }
  return true;
}

API.interceptors.request.use((config) => {
  const token = localStorage.getItem("token");
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  // FormData needs the browser-generated multipart boundary. The axios default
  // "application/json" Content-Type would break multi-file product uploads.
  if (typeof FormData !== "undefined" && config.data instanceof FormData) {
    if (config.headers && typeof config.headers.delete === "function") {
      config.headers.delete("Content-Type");
    } else if (config.headers) {
      delete config.headers["Content-Type"];
      delete config.headers["content-type"];
    }
  }

  if (shouldTrackBusy(config)) {
    config.__busyTracked = true;
    beginBusyRequest();
  }

  return config;
});

function releaseBusy(config) {
  if (config?.__busyTracked) {
    config.__busyTracked = false;
    endBusyRequest();
  }
}

// Global gates for first-login password setup + profile completion.
API.interceptors.response.use(
  (response) => {
    releaseBusy(response.config);
    return response;
  },
  (error) => {
    releaseBusy(error?.config);

    const data = error?.response?.data;
    const status = error?.response?.status;

    if (
      status === 403 &&
      (data?.requiresPasswordChange === true ||
        data?.passwordSetupStatus === "PASSWORD_SETUP_REQUIRED")
    ) {
      // Don't bounce away while the user is already completing setup-password.
      if (
        typeof window !== "undefined" &&
        window.location.pathname === "/setup-password"
      ) {
        return Promise.reject(error);
      }
      localStorage.setItem("requiresPasswordChange", "true");
      const target = data.redirectTo || "/setup-password";
      if (
        typeof window !== "undefined" &&
        window.location.pathname !== target
      ) {
        window.location.assign(target);
      }
      return Promise.reject(error);
    }

    if (status === 403 && data?.requiresProfileCompletion) {
      const role = localStorage.getItem("role") ?? "";
      const isSuperAdmin = localStorage.getItem("isSuperAdmin") === "true";
      if (skipsProfileCompletion(role, isSuperAdmin)) {
        localStorage.setItem("requiresProfileCompletion", "false");
        return Promise.reject(error);
      }

      const target = data.redirectTo || "/profile/complete";
      localStorage.setItem("requiresProfileCompletion", "true");
      if (data.redirectTo) {
        localStorage.setItem("redirectTo", data.redirectTo);
      }
      if (typeof window !== "undefined" && window.location.pathname !== target) {
        window.location.assign(target);
      }
    }
    return Promise.reject(error);
  }
);

export default API;
