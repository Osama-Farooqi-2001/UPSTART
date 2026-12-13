import API from "./api";
import { normalizeList } from "./apiUtils";

function pick(dto, ...keys) {
  for (const key of keys) {
    if (dto?.[key] !== undefined && dto?.[key] !== null) {
      return dto[key];
    }
  }
  return undefined;
}

export function mapVendorProductImage(dto = {}) {
  return {
    id: pick(dto, "id", "Id"),
    imageUrl: pick(dto, "imageUrl", "ImageUrl") ?? "",
    sortOrder: pick(dto, "sortOrder", "SortOrder") ?? 0,
    isFeatured: pick(dto, "isFeatured", "IsFeatured") === true,
    altText: pick(dto, "altText", "AltText") ?? "",
  };
}

export function mapVendorProductVariant(dto = {}) {
  return {
    id: pick(dto, "id", "Id"),
    name: pick(dto, "name", "Name") ?? "",
    sku: pick(dto, "sku", "Sku") ?? "",
    price: pick(dto, "price", "Price") ?? null,
    salePrice: pick(dto, "salePrice", "SalePrice") ?? null,
    quantity: pick(dto, "quantity", "Quantity") ?? 0,
    isActive: pick(dto, "isActive", "IsActive") !== false,
    imageUrl: pick(dto, "imageUrl", "ImageUrl") ?? "",
    attributesJson: pick(dto, "attributesJson", "AttributesJson") ?? "",
  };
}

export function mapInventoryMovement(dto = {}) {
  return {
    id: pick(dto, "id", "Id"),
    productId: pick(dto, "productId", "ProductId"),
    productName: pick(dto, "productName", "ProductName") ?? "",
    sku: pick(dto, "sku", "Sku") ?? "",
    vendorId: pick(dto, "vendorId", "VendorId") ?? "",
    transactionType: pick(dto, "transactionType", "TransactionType") ?? "",
    previousQuantity: pick(dto, "previousQuantity", "PreviousQuantity") ?? 0,
    newQuantity: pick(dto, "newQuantity", "NewQuantity") ?? 0,
    quantityChanged: pick(dto, "quantityChanged", "QuantityChanged") ?? 0,
    reason: pick(dto, "reason", "Reason") ?? "",
    notes: pick(dto, "notes", "Notes") ?? "",
    referenceId: pick(dto, "referenceId", "ReferenceId") ?? "",
    createdBy: pick(dto, "createdBy", "CreatedBy") ?? "",
    createdAt: pick(dto, "createdAt", "CreatedAt"),
  };
}

export function mapApprovalHistory(dto = {}) {
  return {
    id: pick(dto, "id", "Id"),
    fromStatus: pick(dto, "fromStatus", "FromStatus") ?? "",
    toStatus: pick(dto, "toStatus", "ToStatus") ?? "",
    actorUserId: pick(dto, "actorUserId", "ActorUserId") ?? "",
    reason: pick(dto, "reason", "Reason") ?? "",
    createdAt: pick(dto, "createdAt", "CreatedAt"),
  };
}

export function mapActivityLog(dto = {}) {
  return {
    id: pick(dto, "id", "Id"),
    action: pick(dto, "action", "Action") ?? "",
    summary: pick(dto, "summary", "Summary") ?? "",
    actorUserId: pick(dto, "actorUserId", "ActorUserId") ?? "",
    createdAt: pick(dto, "createdAt", "CreatedAt"),
  };
}

export function mapCategoryLookup(dto = {}) {
  const children = normalizeList(pick(dto, "children", "Children") ?? []).map(mapCategoryLookup);
  return {
    id: pick(dto, "id", "Id"),
    name: pick(dto, "name", "Name") ?? "",
    slug: pick(dto, "slug", "Slug") ?? "",
    parentId: pick(dto, "parentId", "ParentId") ?? null,
    sortOrder: pick(dto, "sortOrder", "SortOrder") ?? 0,
    children,
  };
}

export function mapBrandLookup(dto = {}) {
  return {
    id: pick(dto, "id", "Id"),
    name: pick(dto, "name", "Name") ?? "",
    slug: pick(dto, "slug", "Slug") ?? "",
  };
}

/** Normalize product DTO casing from ASP.NET responses. */
export function mapVendorProduct(dto = {}) {
  const images = normalizeList(pick(dto, "images", "Images") ?? []).map(mapVendorProductImage);
  const imageUrls =
    normalizeList(pick(dto, "imageUrls", "ImageUrls") ?? []).filter(Boolean).length > 0
      ? normalizeList(pick(dto, "imageUrls", "ImageUrls"))
      : images.map((img) => img.imageUrl).filter(Boolean);

  return {
    id: pick(dto, "id", "Id"),
    vendorId: pick(dto, "vendorId", "VendorId") ?? "",
    vendorName: pick(dto, "vendorName", "VendorName") ?? "",
    name: pick(dto, "name", "Name") ?? "",
    slug: pick(dto, "slug", "Slug") ?? "",
    shortDescription: pick(dto, "shortDescription", "ShortDescription") ?? "",
    description: pick(dto, "description", "Description") ?? "",
    productType: pick(dto, "productType", "ProductType") ?? "Simple",
    categoryId: pick(dto, "categoryId", "CategoryId") ?? null,
    categoryName: pick(dto, "categoryName", "CategoryName") ?? "",
    subcategoryId: pick(dto, "subcategoryId", "SubcategoryId") ?? null,
    subcategoryName: pick(dto, "subcategoryName", "SubcategoryName") ?? "",
    brandId: pick(dto, "brandId", "BrandId") ?? null,
    brandName: pick(dto, "brandName", "BrandName") ?? "",
    sku: pick(dto, "sku", "Sku") ?? "",
    barcode: pick(dto, "barcode", "Barcode") ?? "",
    tags: pick(dto, "tags", "Tags") ?? "",
    searchKeywords: pick(dto, "searchKeywords", "SearchKeywords") ?? "",

    price: pick(dto, "price", "Price") ?? 0,
    salePrice: pick(dto, "salePrice", "SalePrice") ?? null,
    costPrice: pick(dto, "costPrice", "CostPrice") ?? null,
    wholesalePrice: pick(dto, "wholesalePrice", "WholesalePrice") ?? null,
    discountPercent: pick(dto, "discountPercent", "DiscountPercent") ?? null,
    currency: pick(dto, "currency", "Currency") ?? "PKR",
    taxRate: pick(dto, "taxRate", "TaxRate") ?? null,
    saleStartAt: pick(dto, "saleStartAt", "SaleStartAt") ?? null,
    saleEndAt: pick(dto, "saleEndAt", "SaleEndAt") ?? null,

    initialQuantity: pick(dto, "initialQuantity", "InitialQuantity") ?? 0,
    currentQuantity: pick(dto, "currentQuantity", "CurrentQuantity") ?? 0,
    reservedQuantity: pick(dto, "reservedQuantity", "ReservedQuantity") ?? 0,
    availableQuantity: pick(dto, "availableQuantity", "AvailableQuantity") ?? 0,
    stockThreshold: pick(dto, "stockThreshold", "StockThreshold") ?? 10,
    allowBackorders: pick(dto, "allowBackorders", "AllowBackorders") === true,
    manageStock: pick(dto, "manageStock", "ManageStock") !== false,
    isLowStock: pick(dto, "isLowStock", "IsLowStock") === true,
    isOutOfStock: pick(dto, "isOutOfStock", "IsOutOfStock") === true,
    inventoryStatus:
      pick(dto, "inventoryStatus", "InventoryStatus") ||
      (pick(dto, "isOutOfStock", "IsOutOfStock") === true
        ? "Out of Stock"
        : pick(dto, "isLowStock", "IsLowStock") === true
          ? "Low Stock"
          : "In Stock"),
    unitsSold: pick(dto, "unitsSold", "UnitsSold") ?? 0,
    unitOfMeasure: pick(dto, "unitOfMeasure", "UnitOfMeasure") ?? "",
    isBestSeller: pick(dto, "isBestSeller", "IsBestSeller") === true,

    isActive: pick(dto, "isActive", "IsActive") !== false,
    status: pick(dto, "status", "Status") ?? "",
    approvalStatus: pick(dto, "approvalStatus", "ApprovalStatus") ?? "",
    rejectionReason: pick(dto, "rejectionReason", "RejectionReason") ?? "",
    publishedAt: pick(dto, "publishedAt", "PublishedAt") ?? null,
    createdAt: pick(dto, "createdAt", "CreatedAt"),
    updatedAt: pick(dto, "updatedAt", "UpdatedAt"),
    rowVersion: pick(dto, "rowVersion", "RowVersion") ?? null,

    weight: pick(dto, "weight", "Weight") ?? null,
    weightUnit: pick(dto, "weightUnit", "WeightUnit") ?? "",
    length: pick(dto, "length", "Length") ?? null,
    width: pick(dto, "width", "Width") ?? null,
    height: pick(dto, "height", "Height") ?? null,
    dimensionUnit: pick(dto, "dimensionUnit", "DimensionUnit") ?? "",
    shippingRequired: pick(dto, "shippingRequired", "ShippingRequired") !== false,
    freeShipping: pick(dto, "freeShipping", "FreeShipping") === true,
    shippingClass: pick(dto, "shippingClass", "ShippingClass") ?? "",
    processingTimeDays: pick(dto, "processingTimeDays", "ProcessingTimeDays") ?? null,

    seoTitle: pick(dto, "seoTitle", "SeoTitle") ?? "",
    seoDescription: pick(dto, "seoDescription", "SeoDescription") ?? "",
    seoKeywords: pick(dto, "seoKeywords", "SeoKeywords") ?? "",
    canonicalUrl: pick(dto, "canonicalUrl", "CanonicalUrl") ?? "",
    specificationsJson: pick(dto, "specificationsJson", "SpecificationsJson") ?? "",

    images,
    imageUrls,
    variants: normalizeList(pick(dto, "variants", "Variants") ?? []).map(mapVendorProductVariant),
    approvalHistory: normalizeList(pick(dto, "approvalHistory", "ApprovalHistory") ?? []).map(
      mapApprovalHistory
    ),
    activityLogs: normalizeList(pick(dto, "activityLogs", "ActivityLogs") ?? []).map(mapActivityLog),
    inventoryMovements: normalizeList(
      pick(dto, "inventoryMovements", "InventoryMovements") ?? []
    ).map(mapInventoryMovement),
  };
}

function unwrapProduct(data) {
  return mapVendorProduct(data?.item ?? data?.Item ?? data);
}

function unwrapPagedProducts(data) {
  return {
    page: pick(data, "page", "Page") ?? 1,
    pageSize: pick(data, "pageSize", "PageSize") ?? 20,
    totalCount: pick(data, "totalCount", "TotalCount") ?? 0,
    items: normalizeList(pick(data, "items", "Items") ?? data).map(mapVendorProduct),
  };
}

function unwrapPagedMovements(data) {
  return {
    page: pick(data, "page", "Page") ?? 1,
    pageSize: pick(data, "pageSize", "PageSize") ?? 50,
    totalCount: pick(data, "totalCount", "TotalCount") ?? 0,
    items: normalizeList(pick(data, "items", "Items") ?? data).map(mapInventoryMovement),
  };
}

function cleanParams(params = {}) {
  const out = {};
  Object.entries(params).forEach(([key, value]) => {
    if (value === undefined || value === null || value === "" || value === "all") {
      return;
    }
    out[key] = value;
  });
  return out;
}

export async function fetchVendorProducts(params = {}) {
  const response = await API.get("/vendor/products", { params: cleanParams(params) });
  return unwrapPagedProducts(response.data);
}

export async function fetchVendorProduct(id) {
  const response = await API.get(`/vendor/products/${id}`);
  return unwrapProduct(response.data);
}

export async function createVendorProduct(body) {
  const response = await API.post("/vendor/products", body);
  return unwrapProduct(response.data);
}

export async function updateVendorProduct(id, body) {
  const response = await API.put(`/vendor/products/${id}`, body);
  return unwrapProduct(response.data);
}

export async function deleteVendorProduct(id) {
  const response = await API.delete(`/vendor/products/${id}`);
  return response.data;
}

export async function duplicateVendorProduct(id) {
  const response = await API.post(`/vendor/products/${id}/duplicate`);
  return unwrapProduct(response.data);
}

export async function submitVendorProduct(id) {
  const response = await API.post(`/vendor/products/${id}/submit-for-approval`);
  return unwrapProduct(response.data);
}

export async function publishVendorProduct(id) {
  const response = await API.post(`/vendor/products/${id}/publish`);
  return unwrapProduct(response.data);
}

export async function archiveVendorProduct(id) {
  const response = await API.post(`/vendor/products/${id}/archive`);
  return response.data;
}

export async function activateVendorProduct(id) {
  const response = await API.post(`/vendor/products/${id}/activate`);
  return response.data;
}

export async function deactivateVendorProduct(id) {
  const response = await API.post(`/vendor/products/${id}/deactivate`);
  return response.data;
}

export async function bulkActivate({ productIds }) {
  const response = await API.post("/vendor/products/bulk/activate", { productIds });
  return response.data;
}

export async function bulkDeactivate({ productIds }) {
  const response = await API.post("/vendor/products/bulk/deactivate", { productIds });
  return response.data;
}

export async function bulkArchive({ productIds }) {
  const response = await API.post("/vendor/products/bulk/archive", { productIds });
  return response.data;
}

/** Wave 2: download filtered product list as CSV. */
export async function exportVendorProductsCsv(params = {}) {
  const response = await API.get("/vendor/products/export.csv", {
    params: cleanParams(params),
    responseType: "blob",
  });
  const blob = new Blob([response.data], { type: "text/csv;charset=utf-8" });
  const url = window.URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = `products-${Date.now()}.csv`;
  document.body.appendChild(a);
  a.click();
  a.remove();
  window.URL.revokeObjectURL(url);
}

export async function uploadVendorProductImages(id, files) {
  const formData = new FormData();
  const list = Array.from(files || []).filter(Boolean);
  // Repeat the same field name so ASP.NET binds List<IFormFile> / Request.Form.Files.
  list.forEach((file) => formData.append("files", file, file.name));
  // Do not set Content-Type manually — the browser must add the multipart boundary.
  const response = await API.post(`/vendor/products/${id}/images`, formData);
  return unwrapProduct(response.data);
}

export async function deleteVendorProductImage(id, imageId) {
  const response = await API.delete(`/vendor/products/${id}/images/${imageId}`);
  return response.data;
}

export async function updateVendorProductImage(id, imageId, body) {
  const response = await API.patch(`/vendor/products/${id}/images/${imageId}`, body);
  return response.data;
}

export async function reorderVendorProductImages(id, { imageIdsInOrder }) {
  const response = await API.put(`/vendor/products/${id}/images/reorder`, { imageIdsInOrder });
  return response.data;
}

export async function fetchVendorInventory(params = {}) {
  const response = await API.get("/vendor/inventory", { params: cleanParams(params) });
  return unwrapPagedProducts(response.data);
}

export async function adjustVendorInventory(body) {
  const response = await API.post("/vendor/inventory/adjustments", body);
  return unwrapProduct(response.data);
}

export async function fetchInventoryMovements(params = {}) {
  const response = await API.get("/vendor/inventory/movements", { params: cleanParams(params) });
  return unwrapPagedMovements(response.data);
}

export async function fetchLowStockInventory() {
  const response = await API.get("/vendor/inventory/low-stock");
  return normalizeList(response.data?.items ?? response.data).map(mapVendorProduct);
}

export async function fetchVendorDashboardAnalytics() {
  const response = await API.get("/vendor/dashboard/analytics");
  const dto = response.data ?? {};
  const analytics = pick(dto, "analytics", "Analytics") ?? dto;
  return {
    summary: pick(analytics, "summary", "Summary") ?? null,
    statusDistribution: normalizeList(
      pick(analytics, "statusDistribution", "StatusDistribution") ?? []
    ).map((row) => ({
      status: pick(row, "status", "Status") ?? "",
      count: pick(row, "count", "Count") ?? 0,
    })),
    bestSellers: normalizeList(pick(analytics, "bestSellers", "BestSellers") ?? []).map(
      (row) => ({
        productId: pick(row, "productId", "ProductId"),
        productName: pick(row, "productName", "ProductName") ?? "",
        unitsSold: pick(row, "unitsSold", "UnitsSold") ?? 0,
        revenue: pick(row, "revenue", "Revenue") ?? 0,
      })
    ),
    productsCreatedOverTime: normalizeList(
      pick(analytics, "productsCreatedOverTime", "ProductsCreatedOverTime") ?? []
    ).map((row) => ({
      date: pick(row, "date", "Date") ?? "",
      count: pick(row, "count", "Count") ?? 0,
    })),
    activity: pick(dto, "activity", "Activity") ?? null,
  };
}

export async function fetchVendorDashboardSummary() {
  const response = await API.get("/vendor/dashboard/summary");
  const dto = response.data ?? {};
  return {
    totalProducts: pick(dto, "totalProducts", "TotalProducts") ?? 0,
    activeProducts: pick(dto, "activeProducts", "ActiveProducts") ?? 0,
    draftProducts: pick(dto, "draftProducts", "DraftProducts") ?? 0,
    pendingApproval: pick(dto, "pendingApproval", "PendingApproval") ?? 0,
    rejectedProducts: pick(dto, "rejectedProducts", "RejectedProducts") ?? 0,
    outOfStock: pick(dto, "outOfStock", "OutOfStock") ?? 0,
    lowStock: pick(dto, "lowStock", "LowStock") ?? 0,
    totalInventoryValue: pick(dto, "totalInventoryValue", "TotalInventoryValue") ?? 0,
  };
}

export async function fetchVendorDashboardActivity() {
  const response = await API.get("/vendor/dashboard/recent-activity");
  const dto = response.data ?? {};
  return {
    recentlyCreated: normalizeList(
      pick(dto, "recentlyCreated", "RecentlyCreated") ?? []
    ).map(mapVendorProduct),
    recentlyUpdated: normalizeList(
      pick(dto, "recentlyUpdated", "RecentlyUpdated") ?? []
    ).map(mapVendorProduct),
    awaitingApproval: normalizeList(
      pick(dto, "awaitingApproval", "AwaitingApproval") ?? []
    ).map(mapVendorProduct),
    recentInventoryChanges: normalizeList(
      pick(dto, "recentInventoryChanges", "RecentInventoryChanges") ?? []
    ).map(mapInventoryMovement),
  };
}

export async function fetchProductCategories() {
  const response = await API.get("/vendor/lookups/categories");
  return normalizeList(response.data?.items ?? response.data).map(mapCategoryLookup);
}

export async function fetchProductBrands() {
  const response = await API.get("/vendor/lookups/brands");
  return normalizeList(response.data?.items ?? response.data).map(mapBrandLookup);
}

export async function fetchPendingProductApprovals(params = {}) {
  const response = await API.get("/admin/products/pending", { params: cleanParams(params) });
  return unwrapPagedProducts(response.data);
}

export async function approveProduct(id) {
  const response = await API.post(`/admin/products/${id}/approve`);
  return unwrapProduct(response.data);
}

export async function rejectProduct(id, { reason }) {
  const response = await API.post(`/admin/products/${id}/reject`, { reason });
  return unwrapProduct(response.data);
}

export async function fetchProductVariants(productId) {
  const response = await API.get(`/vendor/products/${productId}/variants`);
  return normalizeList(response.data?.items ?? response.data).map(mapVendorProductVariant);
}

export async function upsertProductVariant(productId, body) {
  const response = await API.post(`/vendor/products/${productId}/variants`, body);
  return mapVendorProductVariant(response.data?.item ?? response.data);
}

export async function deleteProductVariant(productId, variantId) {
  const response = await API.delete(`/vendor/products/${productId}/variants/${variantId}`);
  return response.data;
}
