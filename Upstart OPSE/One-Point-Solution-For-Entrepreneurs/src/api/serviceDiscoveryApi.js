import API from "./api";
import { normalizeList } from "./apiUtils";

function mapPackage(dto = {}) {
  return {
    packageKey: dto.packageKey ?? dto.PackageKey ?? "",
    serviceType: dto.serviceType ?? dto.ServiceType ?? "",
    providerUserId: dto.providerUserId ?? dto.ProviderUserId ?? "",
    providerName: dto.providerName ?? dto.ProviderName ?? "",
    providerImageUrl: dto.providerImageUrl ?? dto.ProviderImageUrl ?? null,
    packageName: dto.packageName ?? dto.PackageName ?? "",
    shortDescription: dto.shortDescription ?? dto.ShortDescription ?? "",
    price: Number(dto.price ?? dto.Price ?? 0),
    currency: dto.currency ?? dto.Currency ?? "PKR",
    priceUnit: dto.priceUnit ?? dto.PriceUnit ?? "",
    category: dto.category ?? dto.Category ?? "",
    city: dto.city ?? dto.City ?? "",
    highlights: normalizeList(dto.highlights ?? dto.Highlights),
    specs: dto.specs ?? dto.Specs ?? {},
    averageRating: dto.averageRating ?? dto.AverageRating ?? null,
    reviewCount: dto.reviewCount ?? dto.ReviewCount ?? null,
  };
}

export async function discoverServicePackages(params = {}) {
  const response = await API.get("/services/discover", {
    params: {
      serviceType: params.serviceType || undefined,
      search: params.search || undefined,
      minPrice: params.minPrice,
      maxPrice: params.maxPrice,
      category: params.category || undefined,
      channel: params.channel || undefined,
      deliveryType: params.deliveryType || undefined,
      coverage: params.coverage || undefined,
      city: params.city || undefined,
      maxDeliveryDays: params.maxDeliveryDays,
      sameDayOnly: params.sameDayOnly,
      take: params.take ?? 60,
      skip: params.skip ?? 0,
    },
  });
  const data = response.data ?? {};
  return {
    serviceType: data.serviceType ?? data.ServiceType ?? "All",
    total: data.total ?? data.Total ?? 0,
    items: normalizeList(data.items ?? data.Items).map(mapPackage),
    categories: normalizeList(data.categories ?? data.Categories),
    channels: normalizeList(data.channels ?? data.Channels),
    coverageAreas: normalizeList(data.coverageAreas ?? data.CoverageAreas),
    cities: normalizeList(data.cities ?? data.Cities),
    noResultsMessage:
      data.noResultsMessage ??
      data.NoResultsMessage ??
      null,
  };
}

export async function compareServicePackages({ serviceType, packageKeys }) {
  const response = await API.post("/services/compare", {
    serviceType,
    packageKeys,
  });
  const data = response.data ?? {};
  return {
    serviceType: data.serviceType ?? data.ServiceType ?? serviceType,
    packages: normalizeList(data.packages ?? data.Packages).map((row) => ({
      package: mapPackage(row.package ?? row.Package),
      attributes: normalizeList(row.attributes ?? row.Attributes).map((a) => ({
        key: a.key ?? a.Key ?? "",
        label: a.label ?? a.Label ?? "",
        status: a.status ?? a.Status ?? "Value",
        displayValue: a.displayValue ?? a.DisplayValue ?? "",
        isPrice: a.isPrice ?? a.IsPrice ?? false,
        isLowestPrice: a.isLowestPrice ?? a.IsLowestPrice ?? false,
      })),
    })),
    attributeLabels: normalizeList(data.attributeLabels ?? data.AttributeLabels),
    lowestPricePackageKey:
      data.lowestPricePackageKey ?? data.LowestPricePackageKey ?? null,
    summary: data.summary ?? data.Summary ?? "",
  };
}

export const COMPARE_STORAGE_KEY = "upstart.serviceCompare.v1";

export function readCompareSelection() {
  try {
    const raw = localStorage.getItem(COMPARE_STORAGE_KEY);
    if (!raw) return { serviceType: "Marketing", packageKeys: [] };
    const parsed = JSON.parse(raw);
    return {
      serviceType: parsed.serviceType || "Marketing",
      packageKeys: Array.isArray(parsed.packageKeys)
        ? parsed.packageKeys.slice(0, 3)
        : [],
    };
  } catch {
    return { serviceType: "Marketing", packageKeys: [] };
  }
}

export function writeCompareSelection(selection) {
  localStorage.setItem(
    COMPARE_STORAGE_KEY,
    JSON.stringify({
      serviceType: selection.serviceType || "Marketing",
      packageKeys: (selection.packageKeys || []).slice(0, 3),
    })
  );
  window.dispatchEvent(new CustomEvent("upstart:compare-changed"));
}
