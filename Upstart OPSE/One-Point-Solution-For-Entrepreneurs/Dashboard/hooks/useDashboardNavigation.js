import { useState, useCallback, useMemo, useEffect } from "react";
import { useNavigate, useLocation } from "react-router-dom";
import { PATH_TO_VIEW, VIEW_KEYS } from "../constants/views";

function parseDashboardSearch(search) {
  const params = new URLSearchParams(search);
  const view = params.get("view") || VIEW_KEYS.DASHBOARD;
  const viewParams = {};
  params.forEach((value, key) => {
    if (key !== "view")
    {
      viewParams[key] = value;
    }
  });
  return { view, viewParams };
}

function buildDashboardSearch(viewKey, viewParams = {}) {
  const params = new URLSearchParams();
  if (viewKey && viewKey !== VIEW_KEYS.DASHBOARD) {
    params.set("view", viewKey);
  }
  Object.entries(viewParams).forEach(([key, value]) => {
    if (value != null && value !== "") {
      params.set(key, String(value));
    }
  });
  const qs = params.toString();
  return qs ? `?${qs}` : "";
}

export function useDashboardNavigation() {
  const navigate = useNavigate();
  const location = useLocation();
  const [openSection, setOpenSection] = useState(null);

  const parsed = parseDashboardSearch(location.search);
  const [currentView, setCurrentView] = useState(parsed.view);
  const [viewParams, setViewParams] = useState(parsed.viewParams);

  useEffect(() => {
    const next = parseDashboardSearch(location.search);
    setCurrentView(next.view);
    setViewParams(next.viewParams);
  }, [location.search]);

  const toggleSection = useCallback((label) => {
    setOpenSection((prev) => (prev === label ? null : label));
  }, []);

  const navigateToView = useCallback(
    (viewKey, params = {}) => {
      const search = buildDashboardSearch(viewKey, params);
      navigate({ pathname: "/dashboard", search });
    },
    [navigate]
  );

  const handleNavigate = useCallback(
    (path, extraParams = {}) => {
      if (!path) {
        navigateToView(VIEW_KEYS.DASHBOARD, extraParams);
        return;
      }

      const [pathname, query = ""] = String(path).split("?");
      const viewKey = PATH_TO_VIEW[pathname] || VIEW_KEYS.DASHBOARD;
      const params = { ...extraParams };
      if (query) {
        new URLSearchParams(query).forEach((value, key) => {
          params[key] = value;
        });
      }
      navigateToView(viewKey, params);
    },
    [navigateToView]
  );

  const handleGoBack = useCallback(() => {
    navigate(-1);
  }, [navigate]);

  const navigationValue = useMemo(
    () => ({
      openSection,
      currentView,
      viewParams,
      canGoBack: true,
      toggleSection,
      handleNavigate,
      handleGoBack,
      navigateToView,
      setCurrentView,
      setViewParams,
    }),
    [
      openSection,
      currentView,
      viewParams,
      toggleSection,
      handleNavigate,
      handleGoBack,
      navigateToView,
    ]
  );

  return navigationValue;
}
