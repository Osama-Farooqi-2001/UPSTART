import React from "react";
import PageHeader from "./PageHeader";

export default function AccessDenied({ viewName }) {
  return (
    <>
      <PageHeader title="Access Denied" icon="🔒" subtitle="You do not have permission to view this section." />
      <div className="bg-white rounded-xl shadow-md p-8 max-w-xl">
        <p className="text-slate-600">
          {viewName
            ? `Your current role cannot access "${viewName}". Contact an administrator if you need access.`
            : "Your current role cannot access this page. Contact an administrator if you need access."}
        </p>
      </div>
    </>
  );
}
