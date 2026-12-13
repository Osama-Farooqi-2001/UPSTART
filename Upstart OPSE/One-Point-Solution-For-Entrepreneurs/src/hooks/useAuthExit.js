import { useEffect, useCallback } from "react";
import { useNavigate, useLocation } from "react-router-dom";
import { rememberAuthReturn, exitAuth as exitAuthUtil } from "../utils/authReturn";

/**
 * On auth pages: remember return path from Link state, and exit to that page (not browser back).
 */
export function useAuthExit() {
  const navigate = useNavigate();
  const location = useLocation();

  useEffect(() => {
    rememberAuthReturn(location.state?.from);
  }, [location.state?.from]);

  const exitAuth = useCallback(() => {
    exitAuthUtil(navigate, location);
  }, [navigate, location]);

  return exitAuth;
}
