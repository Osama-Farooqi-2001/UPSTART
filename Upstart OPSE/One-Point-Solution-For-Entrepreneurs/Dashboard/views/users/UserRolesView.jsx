import React from "react";
import PageHeader from "../../components/common/PageHeader";
import CardGrid from "../../components/common/CardGrid";

const ROLE_CARDS = [
  { icon: "👑", title: "Admin", desc: "Full system access and control", action: "Manage Admins" },
  { icon: "🚀", title: "Entrepreneur", desc: "Access to business tools", action: "Manage Entrepreneurs" },
  { icon: "🎓", title: "Mentor", desc: "Mentoring and guidance features", action: "Manage Mentors" },
  { icon: "🏪", title: "Vendor", desc: "Marketplace vendor features", action: "Manage Vendors" },
  { icon: "📢", title: "Marketing", desc: "Marketing campaign tools", action: "Manage Marketing" },
  { icon: "👤", title: "User", desc: "Standard user access", action: "Manage Users" },
];

export default function UserRolesView() {
  return (
    <>
      <PageHeader title="User Roles" icon="👥" />
      <CardGrid items={ROLE_CARDS} />
    </>
  );
}
