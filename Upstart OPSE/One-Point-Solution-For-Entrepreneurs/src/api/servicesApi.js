import API from "./api";
import { normalizeList } from "./apiUtils";

export function mapServiceOffering(dto = {}) {
  return {
    id: dto.id,
    userId: dto.userId,
    role: dto.role,
    title: dto.title ?? "",
    description: dto.description ?? "",
    category: dto.category ?? "",
    domain: dto.domain ?? "",
    basePrice: dto.basePrice ?? 0,
    priceUnit: dto.priceUnit ?? "project",
    isActive: dto.isActive ?? false,
    savedAsDraft: dto.savedAsDraft ?? dto.saved_asdraft ?? true,
    createdAt: dto.createdAt,
    updatedAt: dto.updatedAt,
    pricingTiers: (dto.pricingTiers ?? []).map(mapPricingTier),
  };
}

export function mapPricingTier(tier = {}) {
  return {
    id: tier.id,
    tierName: tier.tierName ?? tier.name ?? "",
    description: tier.description ?? "",
    price: tier.price ?? 0,
    deliveryDays: tier.deliveryDays ?? 0,
    features: Array.isArray(tier.features) ? tier.features : [],
  };
}

export async function fetchMyServices() {
  const response = await API.get("/services/me");
  return normalizeList(response.data?.items ?? response.data).map(mapServiceOffering);
}

export async function archiveService(id) {
  const response = await API.post(`/services/${id}/archive`);
  return response.data;
}

export async function fetchAdminServices() {
  const response = await API.get("/services/admin");
  return normalizeList(response.data).map((dto) => ({
    id: dto.id,
    userId: dto.userId,
    ownerName: dto.ownerName ?? "Owner",
    role: dto.role ?? "",
    title: dto.title ?? "",
    price: dto.price ?? 0,
    isActive: dto.isActive ?? false,
    savedAsDraft: dto.savedAsDraft ?? false,
    updatedAt: dto.updatedAt,
  }));
}

export async function createOrUpdateService(payload) {
  const body = {
    title: payload.title ?? "",
    description: payload.description ?? "",
    category: payload.category ?? "",
    domain: payload.domain ?? undefined,
    basePrice: Number(payload.basePrice) || 0,
    priceUnit: payload.priceUnit ?? "project",
    savedAsDraft: Boolean(payload.savedAsDraft),
    pricingTiers: (payload.pricingTiers ?? []).map((t) => ({
      tierName: t.tierName ?? t.name ?? "",
      description: t.description ?? "",
      price: Number(t.price) || 0,
      deliveryDays: Number(t.deliveryDays) || 0,
      features: (t.features ?? []).filter(Boolean),
    })),
  };
  const response = await API.post("/services", body);
  const offering = response.data?.offering ?? response.data;
  return {
    ...response.data,
    offering: offering ? mapServiceOffering(offering) : null,
  };
}
