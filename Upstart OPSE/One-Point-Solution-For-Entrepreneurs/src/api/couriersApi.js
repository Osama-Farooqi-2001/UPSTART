import API from "./api";
import { normalizeList } from "./apiUtils";

export function mapCourierCompareItem(dto = {}) {
  return {
    providerId: dto.providerId ?? dto.userId,
    name: dto.name ?? "Courier",
    rate: Number(dto.rate ?? 0),
    deliveryDays: Number(dto.deliveryDays ?? 0),
    sameDay: Boolean(dto.sameDay),
    vehicleType: dto.vehicleType ?? "",
    averageRating: Number(dto.averageRating ?? 0),
    reviewCount: Number(dto.reviewCount ?? 0),
    coverageMatch: Boolean(dto.coverageMatch),
    city: dto.city ?? "",
    profileImageUrl: dto.profileImageUrl ?? null,
  };
}

export async function compareCouriers({ fromCity, toCity, weightKg, sameDay = false } = {}) {
  const response = await API.get("/couriers/compare", {
    params: {
      fromCity,
      toCity,
      weightKg: weightKg || undefined,
      sameDay: Boolean(sameDay),
    },
  });
  return {
    items: normalizeList(response.data).map(mapCourierCompareItem),
    message: response.data?.message ?? null,
  };
}
