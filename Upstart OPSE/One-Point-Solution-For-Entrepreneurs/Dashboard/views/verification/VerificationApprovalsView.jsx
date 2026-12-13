import React, { useState, useEffect } from "react";
import PageHeader from "../../components/common/PageHeader";
import {
  fetchPendingVerifications,
  approveVerification,
  rejectVerification,
} from "../../../src/api/verificationApi";
import { openProtectedDocument } from "../../../src/api/adminApi";
import { getApiErrorMessage } from "../../../src/api/authApi";

export default function VerificationApprovalsView() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const load = () => {
    setLoading(true);
    setError("");
    fetchPendingVerifications()
      .then(setItems)
      .catch((err) => {
        setItems([]);
        setError(getApiErrorMessage(err, "Unable to load pending verifications."));
      })
      .finally(() => setLoading(false));
  };

  useEffect(() => {
    load();
  }, []);

  const handleApprove = async (userId) => {
    setError("");
    try {
      await approveVerification(userId, "Approved");
      setItems((prev) => prev.filter((item) => item.userId !== userId));
    } catch (err) {
      setError(getApiErrorMessage(err, "Approval failed."));
    }
  };

  const handleReject = async (userId) => {
    const reason = (window.prompt("Rejection reason (required):") ?? "").trim();
    if (!reason) {
      setError("A rejection reason is required.");
      return;
    }
    setError("");
    try {
      await rejectVerification(userId, reason);
      setItems((prev) => prev.filter((item) => item.userId !== userId));
    } catch (err) {
      setError(getApiErrorMessage(err, "Rejection failed."));
    }
  };

  return (
    <>
      <PageHeader
        title="Verification Approvals"
        icon="🏬"
        subtitle="Admin-only. Approve or reject submitted verification requests."
      />
      {error && <p className="mb-4 text-sm text-red-600">{error}</p>}
      {loading ? (
        <div className="text-center py-12 text-slate-500">Loading approvals...</div>
      ) : items.length === 0 ? (
        <div className="bg-white rounded-xl border border-dashed border-slate-300 p-10 text-center text-slate-500">
          No pending verification requests.
        </div>
      ) : (
        <div className="space-y-4">
          {items.map((item) => (
            <div
              key={item.userId}
              className="bg-white rounded-xl shadow-md p-6 flex flex-wrap items-center justify-between gap-4"
            >
              <div>
                <p className="font-semibold text-slate-900">
                  {item.userName ?? item.username ?? item.displayName ?? `User ${item.userId}`}
                </p>
                <p className="text-slate-600 text-sm capitalize">{item.role ?? "user"}</p>
                <p className="text-slate-500 text-sm mt-1">
                  {item.email ?? ""}
                  {item.verificationStatus ? ` · ${item.verificationStatus}` : ""}
                  {item.ntnNumber ? ` · NTN: ${item.ntnNumber}` : ""}
                </p>
                {(item.cnicFrontDocumentUrl || item.cnicDocumentUrl) && (
                  <button
                    type="button"
                    className="text-xs text-blue-600 hover:underline mt-1 inline-block"
                    onClick={async () => {
                      try {
                        await openProtectedDocument(
                          item.cnicFrontDocumentUrl || item.cnicDocumentUrl
                        );
                      } catch (err) {
                        setError(
                          getApiErrorMessage(err, err?.message || "Unable to open document.")
                        );
                      }
                    }}
                  >
                    View CNIC document
                  </button>
                )}
              </div>
              <div className="flex gap-3">
                <button
                  type="button"
                  onClick={() => handleApprove(item.userId)}
                  className="px-4 py-2 bg-green-500 text-white rounded-lg hover:bg-green-600 transition"
                >
                  Approve
                </button>
                <button
                  type="button"
                  onClick={() => handleReject(item.userId)}
                  className="px-4 py-2 bg-red-500 text-white rounded-lg hover:bg-red-600 transition"
                >
                  Reject
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </>
  );
}
