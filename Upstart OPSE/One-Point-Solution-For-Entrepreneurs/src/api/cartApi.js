import API from "./api";

export const SINGLE_VENDOR_CART_MESSAGE =
  "Your cart already contains products from another vendor. Please complete your current order or clear your cart before adding products from this vendor.";

function mapCartItem(dto = {}) {
  return {
    id: dto.id,
    productId: dto.productId,
    productName: dto.productName ?? "",
    unitPrice: dto.unitPrice ?? 0,
    imageUrl: dto.imageUrl,
    quantity: dto.quantity ?? 0,
    availableQuantity: dto.availableQuantity ?? 0,
    lineTotal: dto.lineTotal ?? 0,
    isPurchasable: dto.isPurchasable ?? false,
    vendorId: dto.vendorId ?? "",
    vendorName: dto.vendorName ?? "",
    unitOfMeasure: dto.unitOfMeasure ?? "",
    stockMessage: dto.stockMessage ?? "",
  };
}

function mapCart(dto = {}) {
  const items = Array.isArray(dto.items) ? dto.items.map(mapCartItem) : [];
  const vendorIds = [...new Set(items.map((i) => i.vendorId).filter(Boolean))];
  return {
    items,
    grandTotal: dto.grandTotal ?? items.reduce((s, i) => s + (i.lineTotal || 0), 0),
    itemCount: dto.itemCount ?? items.reduce((s, i) => s + (i.quantity || 0), 0),
    vendorId: dto.vendorId ?? (vendorIds.length === 1 ? vendorIds[0] : null),
    vendorName: dto.vendorName ?? items.find((i) => i.vendorName)?.vendorName ?? null,
    isSingleVendor: dto.isSingleVendor ?? vendorIds.length <= 1,
  };
}

export async function fetchCart() {
  const response = await API.get("/cart");
  return mapCart(response.data);
}

/**
 * Sets the cart quantity for a product. With `{ increment: true }` the quantity is added to what is
 * already in the cart (used by "Add to Cart" buttons). The API rejects quantities above available stock
 * and blocks products from a different vendor than the cart's locked vendor.
 */
export async function addOrUpdateCartItem(productId, quantity, { increment = false } = {}) {
  const response = await API.post("/cart/items", { productId, quantity, increment });
  return mapCart(response.data);
}

export async function updateCartItemQuantity(productId, quantity) {
  const response = await API.put(`/cart/items/${productId}`, { productId, quantity });
  return mapCart(response.data);
}

export async function removeCartItem(productId) {
  const response = await API.delete(`/cart/items/${productId}`);
  return mapCart(response.data);
}

export async function clearCart() {
  const response = await API.post("/cart/clear");
  return mapCart(response.data);
}

export async function checkoutCart(shippingAddress) {
  const response = await API.post("/cart/checkout", {
    shippingAddress: shippingAddress || null,
  });
  return {
    orders: response.data?.orders ?? [],
    orderCount: response.data?.orderCount ?? 0,
  };
}
