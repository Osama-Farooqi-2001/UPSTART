import React from "react";
import { Link, useLocation } from "react-router-dom";
import { authLinkState } from "../utils/authReturn";

/** Link to login/signup that remembers the current page for the auth close (X) button. */
export default function AuthNavLink({ to, children, className, onClick, ...rest }) {
  const location = useLocation();

  return (
    <Link
      to={to}
      state={authLinkState(location)}
      className={className}
      onClick={onClick}
      {...rest}
    >
      {children}
    </Link>
  );
}
