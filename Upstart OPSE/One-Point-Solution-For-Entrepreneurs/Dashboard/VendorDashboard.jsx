import DashboardShell from "./DashboardShell";

export default function VendorDashboard() {
  return (
    <DashboardShell>
      <h2 className="text-2xl font-bold text-slate-800">Vendor Dashboard</h2>
      <p className="text-slate-500 mt-1">Your store and orders.</p>
    </DashboardShell>
  );
}