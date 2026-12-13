import { Navigate } from "react-router-dom";
import { getDashboardByRole } from "../utils/dashboardUtils";

export default function ProtectedRoute({ children, allowedRoles }) {
  const token = localStorage.getItem("token");
  const role  = (localStorage.getItem("role") ?? "").replace(/"/g, "").trim();

  if (!token)
  {
    return <Navigate to="/login" replace />;
  }

  if (allowedRoles && !allowedRoles.includes(role))
  {
    return <Navigate to={getDashboardByRole(role)} replace />;
  }

  return children;
}
