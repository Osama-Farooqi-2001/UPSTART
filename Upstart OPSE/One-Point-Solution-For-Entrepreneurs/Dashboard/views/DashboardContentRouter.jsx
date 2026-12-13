import React from "react";
import { VIEW_KEYS } from "../constants/views";
import AccessDenied from "../components/common/AccessDenied";
import DashboardHomeView from "./DashboardHomeView";
import UsersListView from "./users/UsersListView";
import AddUserView from "./users/AddUserView";
import UserRolesView from "./users/UserRolesView";
import AdminUserProfileView from "./users/AdminUserProfileView";
import NotificationsListView from "./notifications/NotificationsListView";
import SendNotificationView from "./notifications/SendNotificationView";
import ProfileView from "./profile/ProfileView";
import ProfileSettingsView from "./profile/ProfileSettingsView";
import PricingView from "./profile/PricingView";
import FindVendorsView from "./connections/FindVendorsView";
import FindMentorsView from "./connections/FindMentorsView";
import FindMarketingView from "./connections/FindMarketingView";
import FindCourierView from "./connections/FindCourierView";
import MentorBookView from "./connections/MentorBookView";
import FindUsersView from "./connections/FindUsersView";
import FavoritesView from "./connections/FavoritesView";
import PendingConnectionsView from "./connections/PendingConnectionsView";
import MyConnectionsView from "./connections/MyConnectionsView";
import PublicProfileView from "./connections/PublicProfileView";
import InquiriesSplitView from "./inquiries/InquiriesSplitView";
import NonVerifiedView from "./verification/NonVerifiedView";
import VerificationAllView from "./verification/VerificationAllView";
import VerificationApprovalsView from "./verification/VerificationApprovalsView";
import UserReportsView from "./reports/UserReportsView";
import VendorReportsView from "./reports/VendorReportsView";
import MentorReportsView from "./reports/MentorReportsView";
import InboxView from "./messages/InboxView";
import OrdersView from "./orders/OrdersView";
import MarketplaceInventoryView from "./marketplace/MarketplaceInventoryView";
import DiscoverServicesView from "./services/DiscoverServicesView";
import CompareServicesView from "./services/CompareServicesView";
import VendorProductsDashboardView from "./products/VendorProductsDashboardView";
import VendorProductsListView from "./products/VendorProductsListView";
import VendorProductFormView from "./products/VendorProductFormView";
import VendorProductDetailView from "./products/VendorProductDetailView";
import VendorInventoryView from "./products/VendorInventoryView";
import VendorProductOrdersView from "./products/VendorProductOrdersView";
import AdminProductApprovalsView from "./products/AdminProductApprovalsView";
import AdminServiceOfferingsView from "./admin/AdminServiceOfferingsView";
import CartView from "./cart/CartView";
import CheckoutView from "./cart/CheckoutView";
import BookingCheckoutView from "./bookings/BookingCheckoutView";
import MentorAvailabilityView from "./bookings/MentorAvailabilityView";

const VIEW_LABELS = {
  [VIEW_KEYS.USERS]: "All Users",
  [VIEW_KEYS.USERS_ADD]: "Add User",
  [VIEW_KEYS.USERS_ROLES]: "User Roles",
  [VIEW_KEYS.USERS_PROFILE]: "User Profile",
  [VIEW_KEYS.NOTIFICATIONS]: "Notifications",
  [VIEW_KEYS.NOTIFICATIONS_SEND]: "Send Notification",
  [VIEW_KEYS.VERIFICATION_NON_VERIFIED]: "Non-Verified Users",
  [VIEW_KEYS.VERIFICATION_ALL]: "Verification Records",
  [VIEW_KEYS.VERIFICATION_APPROVALS]: "Verification Approvals",
  [VIEW_KEYS.REPORTS_USERS]: "User Reports",
  [VIEW_KEYS.REPORTS_VENDORS]: "Vendor Reports",
  [VIEW_KEYS.REPORTS_MENTORS]: "Mentor Reports",
  [VIEW_KEYS.PROFILE]: "Profile",
  [VIEW_KEYS.PROFILE_SETTINGS]: "Account Settings",
  [VIEW_KEYS.PROFILE_PRICING]: "Service Pricing",
  [VIEW_KEYS.FIND_VENDORS]: "Find Vendors",
  [VIEW_KEYS.FIND_MENTORS]: "Find Mentors",
  [VIEW_KEYS.FIND_MARKETING]: "Find Marketing",
  [VIEW_KEYS.FIND_COURIER]: "Find Couriers",
  [VIEW_KEYS.MENTOR_BOOK]: "Book Sessions",
  [VIEW_KEYS.MENTOR_AVAILABILITY]: "Availability",
  [VIEW_KEYS.FIND_USERS]: "Browse Users",
  [VIEW_KEYS.FAVORITES]: "Favorites",
  [VIEW_KEYS.PENDING_CONNECTIONS]: "Pending Connections",
  [VIEW_KEYS.MY_CONNECTIONS]: "My Connections",
  [VIEW_KEYS.MY_INQUIRIES]: "My Inquiries",
  [VIEW_KEYS.INQUIRY_INBOX]: "Inquiry Inbox",
  [VIEW_KEYS.PUBLIC_PROFILE]: "Provider Profile",
  [VIEW_KEYS.MESSAGES]: "Messages",
  [VIEW_KEYS.ORDERS]: "Orders",
  [VIEW_KEYS.MARKETPLACE]: "Marketplace",
  [VIEW_KEYS.DISCOVER_SERVICES]: "Discover Services",
  [VIEW_KEYS.COMPARE_SERVICES]: "Compare Services",
  [VIEW_KEYS.PRODUCTS_DASHBOARD]: "Products Dashboard",
  [VIEW_KEYS.PRODUCTS_MANAGE]: "Manage Products",
  [VIEW_KEYS.PRODUCTS_FORM]: "Product Form",
  [VIEW_KEYS.PRODUCTS_DETAIL]: "Product Details",
  [VIEW_KEYS.PRODUCTS_INVENTORY]: "Inventory",
  [VIEW_KEYS.PRODUCTS_ORDERS]: "Product Orders",
  [VIEW_KEYS.PRODUCTS_APPROVALS]: "Product Approvals",
  [VIEW_KEYS.SERVICES_ADMIN]: "Service Offerings",
  [VIEW_KEYS.CART]: "Cart",
  [VIEW_KEYS.CHECKOUT]: "Checkout",
  [VIEW_KEYS.BOOKING_CHECKOUT]: "Session Checkout",
};

function GuardedView({ viewKey, canAccessView, children }) {
  if (!canAccessView(viewKey)) {
    return <AccessDenied viewName={VIEW_LABELS[viewKey]} />;
  }
  return children;
}

export default function DashboardContentRouter({
  currentView,
  viewParams,
  auth,
  stats,
  onNavigate,
  navigateToView,
  canAccessView,
}) {
  const openProfile = (viewKey, params) => navigateToView(viewKey, params);

  switch (currentView) {
    case VIEW_KEYS.DASHBOARD:
      return (
        <GuardedView viewKey={VIEW_KEYS.DASHBOARD} canAccessView={canAccessView}>
          <DashboardHomeView auth={auth} stats={stats} onNavigate={onNavigate} />
        </GuardedView>
      );
    case VIEW_KEYS.USERS:
      return (
        <GuardedView viewKey={VIEW_KEYS.USERS} canAccessView={canAccessView}>
          <UsersListView viewParams={viewParams} navigateToView={navigateToView} />
        </GuardedView>
      );
    case VIEW_KEYS.USERS_PROFILE:
      return (
        <GuardedView viewKey={VIEW_KEYS.USERS_PROFILE} canAccessView={canAccessView}>
          <AdminUserProfileView userId={viewParams?.userId} onNavigate={onNavigate} />
        </GuardedView>
      );
    case VIEW_KEYS.USERS_ADD:
      return (
        <GuardedView viewKey={VIEW_KEYS.USERS_ADD} canAccessView={canAccessView}>
          <AddUserView />
        </GuardedView>
      );
    case VIEW_KEYS.USERS_ROLES:
      return (
        <GuardedView viewKey={VIEW_KEYS.USERS_ROLES} canAccessView={canAccessView}>
          <UserRolesView />
        </GuardedView>
      );
    case VIEW_KEYS.NOTIFICATIONS:
      return (
        <GuardedView viewKey={VIEW_KEYS.NOTIFICATIONS} canAccessView={canAccessView}>
          <NotificationsListView onNavigate={onNavigate} />
        </GuardedView>
      );
    case VIEW_KEYS.NOTIFICATIONS_SEND:
      return (
        <GuardedView viewKey={VIEW_KEYS.NOTIFICATIONS_SEND} canAccessView={canAccessView}>
          <SendNotificationView />
        </GuardedView>
      );
    case VIEW_KEYS.PROFILE:
      return (
        <GuardedView viewKey={VIEW_KEYS.PROFILE} canAccessView={canAccessView}>
          <ProfileView username={auth.username} role={auth.role} />
        </GuardedView>
      );
    case VIEW_KEYS.PROFILE_SETTINGS:
      return (
        <GuardedView viewKey={VIEW_KEYS.PROFILE_SETTINGS} canAccessView={canAccessView}>
          <ProfileSettingsView role={auth.role} />
        </GuardedView>
      );
    case VIEW_KEYS.PROFILE_PRICING:
      return (
        <GuardedView viewKey={VIEW_KEYS.PROFILE_PRICING} canAccessView={canAccessView}>
          <PricingView />
        </GuardedView>
      );
    case VIEW_KEYS.FIND_VENDORS:
      return (
        <GuardedView viewKey={VIEW_KEYS.FIND_VENDORS} canAccessView={canAccessView}>
          <FindVendorsView onOpenProfile={openProfile} />
        </GuardedView>
      );
    case VIEW_KEYS.FIND_MENTORS:
      return (
        <GuardedView viewKey={VIEW_KEYS.FIND_MENTORS} canAccessView={canAccessView}>
          <FindMentorsView onOpenProfile={openProfile} />
        </GuardedView>
      );
    case VIEW_KEYS.FIND_MARKETING:
      return (
        <GuardedView viewKey={VIEW_KEYS.FIND_MARKETING} canAccessView={canAccessView}>
          <FindMarketingView onOpenProfile={openProfile} />
        </GuardedView>
      );
    case VIEW_KEYS.FIND_COURIER:
      return (
        <GuardedView viewKey={VIEW_KEYS.FIND_COURIER} canAccessView={canAccessView}>
          <FindCourierView onOpenProfile={openProfile} />
        </GuardedView>
      );
    case VIEW_KEYS.MENTOR_BOOK:
      return (
        <GuardedView viewKey={VIEW_KEYS.MENTOR_BOOK} canAccessView={canAccessView}>
          <MentorBookView onOpenProfile={openProfile} navigateToView={navigateToView} />
        </GuardedView>
      );
    case VIEW_KEYS.MENTOR_AVAILABILITY:
      return (
        <GuardedView viewKey={VIEW_KEYS.MENTOR_AVAILABILITY} canAccessView={canAccessView}>
          <MentorAvailabilityView />
        </GuardedView>
      );
    case VIEW_KEYS.FIND_USERS:
      return (
        <GuardedView viewKey={VIEW_KEYS.FIND_USERS} canAccessView={canAccessView}>
          <FindUsersView currentUserRole={auth.role} />
        </GuardedView>
      );
    case VIEW_KEYS.FAVORITES:
      return (
        <GuardedView viewKey={VIEW_KEYS.FAVORITES} canAccessView={canAccessView}>
          <FavoritesView onOpenProfile={openProfile} />
        </GuardedView>
      );
    case VIEW_KEYS.PENDING_CONNECTIONS:
      return (
        <GuardedView viewKey={VIEW_KEYS.PENDING_CONNECTIONS} canAccessView={canAccessView}>
          <PendingConnectionsView
            currentUserRole={auth.role}
            onOpenProfile={openProfile}
          />
        </GuardedView>
      );
    case VIEW_KEYS.MY_CONNECTIONS:
      return (
        <GuardedView viewKey={VIEW_KEYS.MY_CONNECTIONS} canAccessView={canAccessView}>
          <MyConnectionsView onOpenProfile={openProfile} />
        </GuardedView>
      );
    case VIEW_KEYS.MY_INQUIRIES:
      return (
        <GuardedView viewKey={VIEW_KEYS.MY_INQUIRIES} canAccessView={canAccessView}>
          <InquiriesSplitView mode="mine" />
        </GuardedView>
      );
    case VIEW_KEYS.INQUIRY_INBOX:
      return (
        <GuardedView viewKey={VIEW_KEYS.INQUIRY_INBOX} canAccessView={canAccessView}>
          <InquiriesSplitView mode="inbox" />
        </GuardedView>
      );
    case VIEW_KEYS.PUBLIC_PROFILE:
      return (
        <GuardedView viewKey={VIEW_KEYS.PUBLIC_PROFILE} canAccessView={canAccessView}>
          <PublicProfileView
            userId={viewParams?.userId}
            currentUserRole={auth.role}
            navigateToView={navigateToView}
          />
        </GuardedView>
      );
    case VIEW_KEYS.VERIFICATION_NON_VERIFIED:
      return (
        <GuardedView viewKey={VIEW_KEYS.VERIFICATION_NON_VERIFIED} canAccessView={canAccessView}>
          <NonVerifiedView />
        </GuardedView>
      );
    case VIEW_KEYS.VERIFICATION_ALL:
      return (
        <GuardedView viewKey={VIEW_KEYS.VERIFICATION_ALL} canAccessView={canAccessView}>
          <VerificationAllView />
        </GuardedView>
      );
    case VIEW_KEYS.VERIFICATION_APPROVALS:
      return (
        <GuardedView viewKey={VIEW_KEYS.VERIFICATION_APPROVALS} canAccessView={canAccessView}>
          <VerificationApprovalsView />
        </GuardedView>
      );
    case VIEW_KEYS.REPORTS_USERS:
      return (
        <GuardedView viewKey={VIEW_KEYS.REPORTS_USERS} canAccessView={canAccessView}>
          <UserReportsView />
        </GuardedView>
      );
    case VIEW_KEYS.REPORTS_VENDORS:
      return (
        <GuardedView viewKey={VIEW_KEYS.REPORTS_VENDORS} canAccessView={canAccessView}>
          <VendorReportsView />
        </GuardedView>
      );
    case VIEW_KEYS.REPORTS_MENTORS:
      return (
        <GuardedView viewKey={VIEW_KEYS.REPORTS_MENTORS} canAccessView={canAccessView}>
          <MentorReportsView />
        </GuardedView>
      );
    case VIEW_KEYS.MESSAGES:
      return (
        <GuardedView viewKey={VIEW_KEYS.MESSAGES} canAccessView={canAccessView}>
          <InboxView viewParams={viewParams} />
        </GuardedView>
      );
    case VIEW_KEYS.ORDERS:
      return (
        <GuardedView viewKey={VIEW_KEYS.ORDERS} canAccessView={canAccessView}>
          <OrdersView />
        </GuardedView>
      );
    case VIEW_KEYS.MARKETPLACE:
      return (
        <GuardedView viewKey={VIEW_KEYS.MARKETPLACE} canAccessView={canAccessView}>
          <MarketplaceInventoryView
            auth={auth}
            onNavigate={onNavigate}
            navigateToView={navigateToView}
          />
        </GuardedView>
      );
    case VIEW_KEYS.DISCOVER_SERVICES:
      return (
        <GuardedView viewKey={VIEW_KEYS.DISCOVER_SERVICES} canAccessView={canAccessView}>
          <DiscoverServicesView
            navigateToView={navigateToView}
            onOpenProfile={(p) => openProfile(VIEW_KEYS.PUBLIC_PROFILE, p)}
          />
        </GuardedView>
      );
    case VIEW_KEYS.COMPARE_SERVICES:
      return (
        <GuardedView viewKey={VIEW_KEYS.COMPARE_SERVICES} canAccessView={canAccessView}>
          <CompareServicesView
            navigateToView={navigateToView}
            viewParams={viewParams}
            onOpenProfile={(p) => openProfile(VIEW_KEYS.PUBLIC_PROFILE, p)}
          />
        </GuardedView>
      );
    case VIEW_KEYS.PRODUCTS_DASHBOARD:
      return (
        <GuardedView viewKey={VIEW_KEYS.PRODUCTS_DASHBOARD} canAccessView={canAccessView}>
          <VendorProductsDashboardView auth={auth} onNavigate={onNavigate} navigateToView={navigateToView} />
        </GuardedView>
      );
    case VIEW_KEYS.PRODUCTS_MANAGE:
      return (
        <GuardedView viewKey={VIEW_KEYS.PRODUCTS_MANAGE} canAccessView={canAccessView}>
          <VendorProductsListView
            auth={auth}
            onNavigate={onNavigate}
            viewParams={viewParams}
            navigateToView={navigateToView}
          />
        </GuardedView>
      );
    case VIEW_KEYS.PRODUCTS_FORM:
      return (
        <GuardedView viewKey={VIEW_KEYS.PRODUCTS_FORM} canAccessView={canAccessView}>
          <VendorProductFormView
            auth={auth}
            viewParams={viewParams}
            onNavigate={onNavigate}
            navigateToView={navigateToView}
          />
        </GuardedView>
      );
    case VIEW_KEYS.PRODUCTS_DETAIL:
      return (
        <GuardedView viewKey={VIEW_KEYS.PRODUCTS_DETAIL} canAccessView={canAccessView}>
          <VendorProductDetailView
            auth={auth}
            viewParams={viewParams}
            onNavigate={onNavigate}
            navigateToView={navigateToView}
          />
        </GuardedView>
      );
    case VIEW_KEYS.PRODUCTS_INVENTORY:
      return (
        <GuardedView viewKey={VIEW_KEYS.PRODUCTS_INVENTORY} canAccessView={canAccessView}>
          <VendorInventoryView auth={auth} onNavigate={onNavigate} navigateToView={navigateToView} />
        </GuardedView>
      );
    case VIEW_KEYS.PRODUCTS_ORDERS:
      return (
        <GuardedView viewKey={VIEW_KEYS.PRODUCTS_ORDERS} canAccessView={canAccessView}>
          <VendorProductOrdersView />
        </GuardedView>
      );
    case VIEW_KEYS.PRODUCTS_APPROVALS:
      return (
        <GuardedView viewKey={VIEW_KEYS.PRODUCTS_APPROVALS} canAccessView={canAccessView}>
          <AdminProductApprovalsView auth={auth} onNavigate={onNavigate} navigateToView={navigateToView} />
        </GuardedView>
      );
    case VIEW_KEYS.SERVICES_ADMIN:
      return (
        <GuardedView viewKey={VIEW_KEYS.SERVICES_ADMIN} canAccessView={canAccessView}>
          <AdminServiceOfferingsView />
        </GuardedView>
      );
    case VIEW_KEYS.CART:
      return (
        <GuardedView viewKey={VIEW_KEYS.CART} canAccessView={canAccessView}>
          <CartView navigateToView={navigateToView} />
        </GuardedView>
      );
    case VIEW_KEYS.CHECKOUT:
      return (
        <GuardedView viewKey={VIEW_KEYS.CHECKOUT} canAccessView={canAccessView}>
          <CheckoutView navigateToView={navigateToView} />
        </GuardedView>
      );
    case VIEW_KEYS.BOOKING_CHECKOUT:
      return (
        <GuardedView viewKey={VIEW_KEYS.BOOKING_CHECKOUT} canAccessView={canAccessView}>
          <BookingCheckoutView viewParams={viewParams} navigateToView={navigateToView} />
        </GuardedView>
      );
    default:
      return (
        <GuardedView viewKey={VIEW_KEYS.DASHBOARD} canAccessView={canAccessView}>
          <DashboardHomeView auth={auth} stats={stats} onNavigate={onNavigate} />
        </GuardedView>
      );
  }
}
