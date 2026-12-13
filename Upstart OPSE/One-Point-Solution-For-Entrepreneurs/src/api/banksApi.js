import API from "./api";
import { normalizeList } from "./apiUtils";

export function mapBank(dto = {}) {
  return {
    bankId: dto.bankId ?? dto.BankId ?? dto.bank_id,
    bankName: dto.bankName ?? dto.BankName ?? dto.bank_name ?? "",
  };
}

/** Fetch banks for the payout-details Bank name dropdown. */
export async function fetchBanks() {
  const response = await API.get("/banks");
  return normalizeList(response.data?.items ?? response.data).map(mapBank);
}
