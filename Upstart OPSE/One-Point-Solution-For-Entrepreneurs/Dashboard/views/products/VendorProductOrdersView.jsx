import React, { useCallback, useEffect, useMemo, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import { fetchProviderOrders, paymentStatusBadgeClass } from "../../../src/api/ordersApi";
import { getApiErrorMessage } from "../../../src/api/authApi";

function isProductOrder(order) {
  const type = String(order.orderType ?? order.OrderType ?? "").toLowerCase();
  if (type === "product") {
    return true;
  }
  const lines = Array.isArray(order.lineItems) ? order.lineItems : [];
  return lines.some((l) => l.productId != null || l.ProductId != null);
}

export default function VendorProductOrdersView() {
  const [orders, setOrders] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      // Provider endpoint scopes to ProviderUserId == me (cannot see other vendors' orders).
      const all = await fetchProviderOrders();
      setOrders(all.filter(isProductOrder));
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load product orders."));
      setOrders([]);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const rows = useMemo(() => {
    const list = [];
    for (const order of orders) {
      const lines = Array.isArray(order.lineItems) ? order.lineItems : [];
      const productLines = lines.filter((l) => l.productId != null || l.ProductId != null);
      if (productLines.length === 0) {
        list.push({
          key: `${order.orderId}-order`,
          orderId: order.orderId,
          orderNumber: order.orderNumber,
          productName: order.listingTitle,
          quantity: 1,
          lineTotal: order.totalAmount,
          status: order.status,
          paymentStatus: order.paymentStatus,
          paymentStatusColor: order.paymentStatusColor,
          createdDate: order.createdDate,
        });
        continue;
      }
      for (const line of productLines) {
        list.push({
          key: `${order.orderId}-${line.id ?? line.productId ?? line.ProductId}`,
          orderId: order.orderId,
          orderNumber: order.orderNumber,
          productName: line.productName ?? line.ProductName ?? order.listingTitle,
          quantity: line.quantity ?? line.Quantity ?? 1,
          unit: line.unitOfMeasure ?? line.UnitOfMeasure ?? "",
          unitPrice: line.unitPrice ?? line.UnitPrice ?? null,
          lineTotal: line.lineTotal ?? line.LineTotal ?? order.totalAmount,
          orderTotal: order.totalAmount,
          status: order.status,
          paymentStatus: order.paymentStatus,
          paymentStatusColor: order.paymentStatusColor,
          createdDate: order.createdDate,
        });
      }
    }
    return list;
  }, [orders]);

  return (
    <>
      <PageHeader
        title="Product orders"
        icon="📦"
        subtitle="Orders sold from your catalog — line items, amounts, and payment status."
      />

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}

      {loading ? (
        <p className="py-12 text-center text-slate-500">Loading product orders…</p>
      ) : rows.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 py-12 text-center text-slate-500">
          No product orders yet.
        </div>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white shadow-sm">
          <table className="min-w-full text-left text-sm">
            <thead className="border-b border-slate-200 bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3 font-semibold">Order</th>
                <th className="px-4 py-3 font-semibold">Product</th>
                <th className="px-4 py-3 font-semibold">Qty</th>
                <th className="px-4 py-3 font-semibold">Line</th>
                <th className="px-4 py-3 font-semibold">Order total</th>
                <th className="px-4 py-3 font-semibold">Status</th>
                <th className="px-4 py-3 font-semibold">Payment</th>
                <th className="px-4 py-3 font-semibold">Created</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {rows.map((row) => (
                <tr key={row.key} className="hover:bg-slate-50/80">
                  <td className="px-4 py-3 font-medium text-slate-900">{row.orderNumber}</td>
                  <td className="px-4 py-3 text-slate-800">{row.productName}</td>
                  <td className="px-4 py-3 text-slate-700">
                    {row.quantity}
                    {row.unit ? ` ${row.unit}` : ""}
                  </td>
                  <td className="px-4 py-3 text-slate-900">
                    PKR {Number(row.lineTotal).toLocaleString()}
                  </td>
                  <td className="px-4 py-3 text-slate-700">
                    PKR {Number(row.orderTotal ?? row.lineTotal).toLocaleString()}
                  </td>
                  <td className="px-4 py-3 text-slate-700">{row.status}</td>
                  <td className="px-4 py-3">
                    <span
                      className={`inline-flex rounded-full border px-2 py-0.5 text-xs font-medium ${paymentStatusBadgeClass(
                        row.paymentStatusColor
                      )}`}
                    >
                      {row.paymentStatus}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-slate-500">
                    {row.createdDate
                      ? new Date(row.createdDate).toLocaleString()
                      : "—"}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}
