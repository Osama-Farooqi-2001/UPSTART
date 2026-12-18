import React, { Suspense, lazy, useEffect } from "react";
import { BrowserRouter, Routes, Route, Navigate, useLocation, useNavigate } from "react-router-dom";

// API
import { testBackend } from "./api/testApi";
import GlobalBusyOverlay from "./components/GlobalBusyOverlay";
import ScrollToTop from "./components/ScrollToTop";

// Layout Constants
import Header from '../LandingPage Components/LandingPageConstants/Header';
import Footer from '../LandingPage Components/LandingPageConstants/Footer';

// Landing pages (light, kept eager for instant first paint)
import Home from '../LandingPage Components/LandingPageMain/LandingpageHome/HomeMaster';
import About from '../LandingPage Components/LandingPageMain/LandingPageAbout/About';
import ContactUs from '../LandingPage Components/LandingPageMain/LandingPageContactUs/ContactUs';

// Authentication Modules (kept eager so auth flow has no flash)
import Login from '../CredentialsValidations/Login';
import Signup from '../CredentialsValidations/Signup';
import ForgotPassword from '../CredentialsValidations/ForgotPassword';
import ResetPassword from '../CredentialsValidations/ResetPassword';
import SetupPassword from '../CredentialsValidations/SetupPassword';
import OtpVerification from '../CredentialsValidations/OtpVerification';

import { fetchDashboardMe } from './api/dashboardApi';
import {
  getDashboardByRole,
  normalizeDashboardRole,
  resolvePostAuthDestination,
  skipsProfileCompletion,
} from './utils/dashboardUtils';

// Heavy / data-driven pages are lazy-loaded (item 14)
const Marketplace = lazy(() => import('../LandingPage Components/LandingPageMain/LandingPageMarketplace/Marketplace'));
const Mentors = lazy(() => import('../LandingPage Components/LandingPageMain/LandingPageMentors/FindMentors'));
const Dashboard = lazy(() => import('../Dashboard/Dashboard'));
const CompleteProfile = lazy(() => import('./components/CompleteProfile'));

function RouteSpinner() {
  return (
    <div className="flex min-h-[60vh] items-center justify-center">
      <div className="flex flex-col items-center gap-3">
        <div className="h-10 w-10 animate-spin rounded-full border-4 border-blue-200 border-t-blue-600" />
        <p className="text-sm font-medium text-slate-500">Loading...</p>
      </div>
    </div>
  );
}

/**
 * Guards every dashboard route: requires a token, and forces incomplete
 * profiles to /profile/complete before any role dashboard can render.
 * The role-aware <Dashboard /> then renders the correct experience per role.
 */
function ProtectedDashboard() {
  const token = localStorage.getItem("token");
  if (!token)
  {
    return <Navigate to="/login" replace />;
  }

  const role = localStorage.getItem("role") ?? "";
  const isSuperAdmin = localStorage.getItem("isSuperAdmin") === "true";
  // Admin / SuperAdmin never get sent to profile completion.
  if (
    !skipsProfileCompletion(role, isSuperAdmin) &&
    localStorage.getItem("requiresProfileCompletion") === "true"
  ) {
    return <Navigate to="/profile/complete" replace />;
  }
  return <Dashboard />;
}

function AppContent() {
  const location = useLocation();
  const navigate = useNavigate();

  const isChromelessPage =
    location.pathname.startsWith('/dashboard') ||
    ['/login', '/signup', '/forgot-password', '/reset-password', '/setup-password', '/verify-otp', '/profile/complete']
      .includes(location.pathname);

  // Backend connectivity probe on load
  useEffect(() => {
    testBackend()
      .then(res => console.log("Backend Response:", res.data))
      .catch(err => console.error("API Error:", err));
  }, []);

  // App bootstrap: when a token exists, resolve the role-based dashboard once
  // and gate incomplete profiles. Runs from public entry points only to avoid
  // duplicate calls on every navigation (item 14).
  useEffect(() => {
    const token = localStorage.getItem('token');
    if (!token)
    {
      return;
    }
    if (!['/', '/dashboard'].includes(location.pathname))
    {
      return;
    }

    fetchDashboardMe()
      .then((dashboard) => {
        const role = normalizeDashboardRole(dashboard.role ?? localStorage.getItem('role') ?? 'User');
        const isSuperAdmin =
          dashboard.isSuperAdmin ?? localStorage.getItem('isSuperAdmin') === 'true';

        const { destination, requiresProfileCompletion, dashboardRoute } =
          resolvePostAuthDestination({
            role,
            isSuperAdmin,
            requiresProfileCompletion: dashboard.requiresProfileCompletion,
            dashboardRoute:
              dashboard.dashboardRoute || getDashboardByRole(role, isSuperAdmin),
            redirectTo: dashboard.redirectTo,
          });

        localStorage.setItem('role', role);
        localStorage.setItem('dashboardRoute', dashboardRoute);
        localStorage.setItem('requiresProfileCompletion', String(requiresProfileCompletion));
        if (destination)
        {
          localStorage.setItem('redirectTo', destination);
        }

        navigate(destination || '/dashboard', { replace: true });
      })
      .catch(() => {
        const fallback = getDashboardByRole(
          localStorage.getItem('role') ?? 'User',
          localStorage.getItem('isSuperAdmin') === 'true'
        );
        navigate(fallback || '/dashboard', { replace: true });
      });
  }, [location.pathname, navigate]);

  return (
    <>
      <ScrollToTop />
      <GlobalBusyOverlay />
      {!isChromelessPage && <Header />}

      <main className="min-h-screen">
        <Suspense fallback={<RouteSpinner />}>
          <Routes>
            <Route path="/" element={<Home />} />
            <Route path="/marketplace" element={<Marketplace />} />
            <Route path="/mentors" element={<Mentors />} />
            <Route path="/about" element={<About />} />
            <Route path="/contact" element={<ContactUs />} />

            <Route path="/login" element={<Login />} />
            <Route path="/signup" element={<Signup />} />
            <Route path="/forgot-password" element={<ForgotPassword />} />
            <Route path="/reset-password" element={<ResetPassword />} />
            <Route path="/setup-password" element={<SetupPassword />} />
            <Route path="/verify-otp" element={<OtpVerification />} />
            <Route path="/profile/complete" element={<CompleteProfile />} />

            {/* Role-based dashboards — all resolve to the role-aware Dashboard,
                which renders the correct layout/content for the signed-in role. */}
            <Route path="/dashboard" element={<ProtectedDashboard />} />
            <Route path="/dashboard/admin" element={<ProtectedDashboard />} />
            <Route path="/dashboard/entrepreneur" element={<ProtectedDashboard />} />
            <Route path="/dashboard/mentor" element={<ProtectedDashboard />} />
            <Route path="/dashboard/vendor" element={<ProtectedDashboard />} />
            <Route path="/dashboard/marketing" element={<ProtectedDashboard />} />
            <Route path="/dashboard/courior" element={<ProtectedDashboard />} />

            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </Suspense>
      </main>

      {!isChromelessPage && <Footer />}
    </>
  );
}

function App() {
  return (
    <BrowserRouter>
      <AppContent />
    </BrowserRouter>
  );
}

export default App;
