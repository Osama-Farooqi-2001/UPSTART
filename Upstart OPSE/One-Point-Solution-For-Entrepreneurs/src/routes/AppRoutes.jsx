import { Routes, Route, Navigate } from "react-router-dom";
import ProtectedRoute from "./ProtectedRoute";
import { getDashboardByRole } from "../utils/dashboardUtils";

import AdminDashboard        from "../../Dashboard/AdminDashboard";
import EntrepreneurDashboard from "../../Dashboard/EntrepreneurDashboard";
import MentorDashboard       from "../../Dashboard/MentorDashboard";
import VendorDashboard       from "../../Dashboard/VendorDashboard";
import MarketingDashboard    from "../../Dashboard/MarketingDashboard";

import Login          from "../../CredentialsValidations/Login";
import Signup         from "../../CredentialsValidations/Signup";
import ForgotPassword from "../../CredentialsValidations/ForgotPassword";

export default function AppRoutes() {
  const role = (localStorage.getItem("role") ?? "").replace(/"/g, "").trim();

  return (
    <Routes>
      {/* Public */}
      <Route path="/login"           element={<Login />} />
      <Route path="/signup"          element={<Signup />} />
      <Route path="/forgot-password" element={<ForgotPassword />} />

      {/* Root → role dashboard */}
      <Route path="/" element={<Navigate to={getDashboardByRole(role)} replace />} />

      {/* Admin */}
      <Route path="/admin/dashboard" element={
        <ProtectedRoute allowedRoles={["Admin"]}>
          <AdminDashboard />
        </ProtectedRoute>
      } />

      {/* Entrepreneur */}
      <Route path="/entrepreneur/dashboard" element={
        <ProtectedRoute allowedRoles={["Entrepreneur"]}>
          <EntrepreneurDashboard />
        </ProtectedRoute>
      } />

      {/* Mentor */}
      <Route path="/mentor/dashboard" element={
        <ProtectedRoute allowedRoles={["Mentor"]}>
          <MentorDashboard />
        </ProtectedRoute>
      } />

      {/* Vendor */}
      <Route path="/vendor/dashboard" element={
        <ProtectedRoute allowedRoles={["Vendor"]}>
          <VendorDashboard />
        </ProtectedRoute>
      } />

      {/* Marketing */}
      <Route path="/marketing/dashboard" element={
        <ProtectedRoute allowedRoles={["Marketing"]}>
          <MarketingDashboard />
        </ProtectedRoute>
      } />

      {/* Catch all */}
      <Route path="*" element={<Navigate to={getDashboardByRole(role)} replace />} />
    </Routes>
  );
}