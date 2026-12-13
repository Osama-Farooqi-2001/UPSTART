import API from "./api";
import { normalizeList } from "./apiUtils";
import { PRODUCT_UNITS } from "../constants/productUnits";

/**
 * Sort values accepted by GET /api/marketplace/items?sort=
 * Best sellers always lead MOST_RELEVANT / BEST_SELLERS / NAME (ranked by units sold).
 * NEWEST / OLDEST / price sorts are strict.
 */
export const MARKETPLACE_SORTS = [
  { value: "MostRelevant", label: "Most relevant" },
  { value: "BestSellers", label: "Best sellers" },
  { value: "Newest", label: "Newest" },
  { value: "Oldest", label: "Oldest" },
  { value: "PriceLowHigh", label: "Price: Low → High" },
  { value: "PriceHighLow", label: "Price: High → Low" },
];

function pick(dto, ...keys) {
  for (const key of keys) {
    if (dto?.[key] !== undefined && dto?.[key] !== null) {
      return dto[key];
    }
  }
  return undefined;
}

function mapImage(dto = {}) {
  return {
    id: pick(dto, "id", "Id"),
    imageUrl: pick(dto, "imageUrl", "ImageUrl") ?? "",
    isFeatured: pick(dto, "isFeatured", "IsFeatured") === true,
    sortOrder: pick(dto, "sortOrder", "SortOrder") ?? 0,
    altText: pick(dto, "altText", "AltText") ?? "",
  };
}

export function mapMarketplaceItem(dto = {}) {
  const initialQuantity = dto.initialQuantity ?? dto.InitialQuantity ?? 0;
  const currentQuantity = dto.currentQuantity ?? dto.CurrentQuantity ?? 0;
  const price = dto.price ?? dto.Price ?? 0;
  const imageUrls = dto.imageUrls ?? dto.ImageUrls ?? [];
  const images = (dto.images ?? dto.Images ?? []).map(mapImage);
  const availableQuantity = pick(dto, "availableQuantity", "AvailableQuantity");
  const availableNum =
    availableQuantity == null ? currentQuantity : Number(availableQuantity);
  const isOutOfStock =
    pick(dto, "isOutOfStock", "IsOutOfStock") === true || availableNum <= 0;
  const isLowStock =
    pick(dto, "isLowStock", "IsLowStock") === true ||
    (availableNum > 0 && availableNum <= 10);
  const inventoryStatus =
    pick(dto, "inventoryStatus", "InventoryStatus") ||
    (isOutOfStock ? "Out of Stock" : isLowStock ? "Low Stock" : "In Stock");

  return {
    id: dto.id ?? dto.Id,
    vendorId: dto.vendorId ?? dto.VendorId ?? "",
    vendorName: dto.vendorName ?? dto.VendorName ?? "",
    name: dto.name ?? dto.Name ?? "",
    sku: dto.sku ?? dto.Sku,
    shortDescription: pick(dto, "shortDescription", "ShortDescription") ?? "",
    description: dto.description ?? dto.Description ?? "",
    categoryId: pick(dto, "categoryId", "CategoryId") ?? null,
    categoryName: pick(dto, "categoryName", "CategoryName") ?? "",
    subcategoryName: pick(dto, "subcategoryName", "SubcategoryName") ?? "",
    brandName: pick(dto, "brandName", "BrandName") ?? "",
    price,
    salePrice: pick(dto, "salePrice", "SalePrice") ?? null,
    effectivePrice: pick(dto, "effectivePrice", "EffectivePrice") ?? price,
    discountPercent: pick(dto, "discountPercent", "DiscountPercent") ?? null,
    currency: pick(dto, "currency", "Currency") ?? "PKR",
    wholesalePrice: dto.wholesalePrice ?? dto.WholesalePrice ?? null,
    unitOfMeasure: dto.unitOfMeasure ?? dto.UnitOfMeasure ?? "",
    initialQuantity,
    currentQuantity,
    /** null = stock is not limited (stock not managed, or backorders allowed). */
    availableQuantity: availableQuantity ?? null,
    manageStock: pick(dto, "manageStock", "ManageStock") !== false,
    allowBackorders: pick(dto, "allowBackorders", "AllowBackorders") === true,
    inStock: pick(dto, "inStock", "InStock") ?? availableNum > 0,
    isLowStock,
    isOutOfStock,
    inventoryStatus,
    isBestSeller: pick(dto, "isBestSeller", "IsBestSeller") === true,
    soldQuantity: pick(dto, "soldQuantity", "SoldQuantity") ?? 0,
    isActive: dto.isActive !== false && dto.IsActive !== false,
    status: dto.status ?? dto.Status ?? "",
    approvalStatus: dto.approvalStatus ?? dto.ApprovalStatus ?? "",
    imageUrls,
    images,
    createdAt: dto.createdAt ?? dto.CreatedAt,
    updatedAt: dto.updatedAt ?? dto.UpdatedAt,
    category: dto.category ?? dto.Category ?? pick(dto, "categoryName", "CategoryName"),
  };
}

function unwrapItem(data) {
  return mapMarketplaceItem(data?.item ?? data);
}

function listParams({ search, sort, categoryId, page, pageSize, lowStockOnly } = {}) {
  return {
    search: search || undefined,
    sort: sort || undefined,
    categoryId: categoryId || undefined,
    page: page || undefined,
    pageSize: pageSize || undefined,
    lowStockOnly: lowStockOnly || undefined,
  };
}

/**
 * Public catalog — products from all vendors.
 * Params: search, sort (see MARKETPLACE_SORTS), categoryId, page, pageSize.
 */
export async function browseMarketplace(options = {}) {
  const response = await API.get("/marketplace/items", { params: listParams(options) });
  const items = normalizeList(response.data?.items ?? response.data).map(mapMarketplaceItem);
  return {
    items,
    totalCount: response.data?.totalCount ?? items.length,
    page: response.data?.page ?? 1,
    pageSize: response.data?.pageSize ?? items.length,
  };
}

/** Public catalog — entrepreneurs and guests browse active products. */
export async function fetchMarketplaceItems(options = {}) {
  return (await browseMarketplace(options)).items;
}

/** Categories that currently contain published products (with counts). */
export async function fetchMarketplaceCategories() {
  const response = await API.get("/marketplace/categories");
  return normalizeList(response.data?.categories ?? response.data).map((c) => ({
    id: pick(c, "id", "Id"),
    name: pick(c, "name", "Name") ?? "",
    parentId: pick(c, "parentId", "ParentId") ?? null,
    productCount: pick(c, "productCount", "ProductCount") ?? 0,
  }));
}

/** Standard units of measure (falls back to the bundled list if the API is unreachable). */
export async function fetchProductUnits() {
  try {
    const response = await API.get("/marketplace/units");
    const units = response.data?.units ?? response.data;
    return Array.isArray(units) && units.length ? units : PRODUCT_UNITS;
  } catch {
    return PRODUCT_UNITS;
  }
}

/** Vendor/Admin managed inventory (own products, or all for admin). */
export async function fetchManagedMarketplaceItems(options = {}) {
  const response = await API.get("/marketplace/items/manage", { params: listParams(options) });
  return normalizeList(response.data?.items ?? response.data).map(mapMarketplaceItem);
}

export async function fetchLowStockMarketplaceItems() {
  const response = await API.get("/marketplace/items/low-stock");
  return normalizeList(response.data?.items ?? response.data).map(mapMarketplaceItem);
}

export async function fetchMarketplaceItemById(id) {
  const response = await API.get(`/marketplace/items/${id}`);
  return unwrapItem(response.data);
}

export async function createMarketplaceItem(payload) {
  const response = await API.post("/marketplace/items", payload);
  return unwrapItem(response.data);
}

export async function updateMarketplaceItem(id, payload) {
  const response = await API.put(`/marketplace/items/${id}`, payload);
  return unwrapItem(response.data);
}

export async function adjustMarketplaceStock(id, { quantityDelta, notes, transactionType } = {}) {
  const response = await API.post(`/marketplace/items/${id}/adjust`, {
    quantityDelta,
    notes: notes || undefined,
    transactionType: transactionType || "Adjust",
  });
  return unwrapItem(response.data);
}

export async function deleteMarketplaceItem(id) {
  const response = await API.delete(`/marketplace/items/${id}`);
  return response.data;
}

export async function uploadMarketplaceImages(id, files) {
  const formData = new FormData();
  const list = Array.from(files || []).filter(Boolean);
  list.forEach((file) => formData.append("files", file, file.name));
  // Let the browser set multipart boundary (do not force Content-Type).
  const response = await API.post(`/marketplace/items/${id}/images`, formData);
  return unwrapItem(response.data);
}
