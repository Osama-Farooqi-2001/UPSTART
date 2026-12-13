/**
 * Standard units of measure for marketplace products.
 * Mirrors Upstart.Constants.ProductUnits on the API (GET /api/marketplace/units is the source of truth;
 * this list is the instant default so forms render without waiting for the request).
 */
export const PRODUCT_UNITS = [
  "Piece",
  "Pack",
  "Set",
  "Pair",
  "Box",
  "Dozen",
  "Bottle",
  "ml",
  "L",
  "kg",
  "g",
  "lb",
  "Packet",
  "Jar",
  "Can",
  "Unit",
  "Meter",
  "cm",
  "Roll",
  "Bundle",
];

/** "5 kg", "12 Piece" — falls back to the bare number when no unit is set. */
export function formatQuantityWithUnit(quantity, unit) {
  const qty = Number(quantity ?? 0);
  return unit ? `${qty} ${unit}` : String(qty);
}

/** "PKR 1,200 / kg" */
export function formatPricePerUnit(price, unit, currency = "PKR") {
  const amount = `${currency} ${Number(price ?? 0).toLocaleString()}`;
  return unit ? `${amount} / ${unit}` : amount;
}
