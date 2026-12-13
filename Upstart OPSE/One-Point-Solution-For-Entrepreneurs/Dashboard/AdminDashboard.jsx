import DashboardShell from "./DashboardShell";

export default function AdminDashboard() {
  return (
    <DashboardShell>
      <h2 className="text-2xl font-bold text-slate-800">Admin Dashboard</h2>
      <p className="text-slate-500 mt-1">Full platform overview.</p>
    </DashboardShell>
  );
}