import API from "./api";
import { normalizeList } from "./apiUtils";
import { mapMyProfile } from "../utils/profileUtils";

export async function fetchMyProfile() {
  const response = await API.get("/profiles/me");
  return mapMyProfile(response.data);
}

export async function fetchProfileRequirements() {
  const response = await API.get("/profiles/me/requirements");
  return response.data;
}

export async function updateMyProfile(payload) {
  const body = {
    ...payload,
    displayPhone: payload.displayPhone ?? payload.phone,
    cnic: payload.cnic ?? payload.CNIC,
  };
  const response = await API.put("/profiles/me", body);
  const data = response.data ?? {};
  const mapped = mapMyProfile(data.profile ?? data);
  mapped.message = data.message ?? data.alert ?? "Profile changes saved.";
  mapped.alert = data.alert ?? data.message ?? mapped.message;
  mapped.success = data.success ?? true;
  return mapped;
}

/** Upload profile picture (tries common ASP.NET route names). */
export async function uploadProfilePicture(file) {
  const attempts = [
    { path: "/profiles/me/profile-image", field: "file" },
    { path: "/profiles/me/profile-image", field: "image" },
    { path: "/profiles/me/avatar", field: "file" },
    { path: "/profiles/me/profile-picture", field: "file" },
    { path: "/profiles/me/photo", field: "file" },
  ];

  let lastError = null;
  for (const { path, field } of attempts) {
    const formData = new FormData();
    formData.append(field, file);
    try {
      const response = await API.post(path, formData, {
        headers: { "Content-Type": "multipart/form-data" },
      });
      const data = response.data ?? {};
      const mapped = mapMyProfile(data.profile ?? data);
      mapped.message = data.message ?? data.alert ?? "Profile picture updated.";
      mapped.alert = data.alert ?? data.message ?? mapped.message;
      mapped.success = data.success ?? true;
      mapped.profileImageUrl = data.profileImageUrl ?? mapped.profileImageUrl;
      return mapped;
    } catch (err) {
      lastError = err;
      const status = err.response?.status;
      if (status && status !== 404 && status !== 405)
      {
        throw err;
      }
    }
  }
  throw lastError ?? new Error("Profile picture upload is not available on the server.");
}

export async function fetchPublicProfile(userId) {
  const response = await API.get(`/profiles/${userId}`);
  return response.data;
}

export async function uploadCnic(file) {
  const formData = new FormData();
  formData.append("file", file);
  const response = await API.post("/profiles/me/cnic-front", formData, {
    headers: { "Content-Type": "multipart/form-data" },
  });
  const data = response.data ?? {};
  return {
    ...data,
    message: data.message ?? data.alert ?? "CNIC front document uploaded.",
    alert: data.alert ?? data.message ?? "CNIC front document uploaded.",
  };
}

export async function uploadCnicBack(file) {
  const formData = new FormData();
  formData.append("file", file);
  const response = await API.post("/profiles/me/cnic-back", formData, {
    headers: { "Content-Type": "multipart/form-data" },
  });
  const data = response.data ?? {};
  return {
    ...data,
    message: data.message ?? data.alert ?? "CNIC back document uploaded.",
    alert: data.alert ?? data.message ?? "CNIC back document uploaded.",
  };
}

/** Legacy document upload — CNIC routes to /profiles/me/cnic */
export async function uploadProfileDocument(file, documentType) {
  if (String(documentType).toLowerCase() === "cnic") {
    return uploadCnic(file);
  }
  const formData = new FormData();
  formData.append("file", file);
  formData.append("documentType", documentType);
  const response = await API.post("/profiles/me/documents", formData, {
    headers: { "Content-Type": "multipart/form-data" },
  });
  return response.data;
}

export async function submitProfileVerification() {
  const response = await API.post("/profiles/me/submit-verification");
  const data = response.data ?? {};
  return {
    ...data,
    message: data.message ?? data.alert ?? "Profile submitted for admin verification.",
    alert: data.alert ?? data.message ?? "Profile submitted for admin verification.",
  };
}

export async function fetchMyPricing() {
  const response = await API.get("/profiles/me/pricing");
  return normalizeList(response.data);
}

export async function updateMyPricing(items) {
  const response = await API.put("/profiles/me/pricing", { items });
  return response.data;
}

export async function fetchMyBankAccount() {
  const response = await API.get("/profiles/me/bank-account");
  return response.data?.bankAccount ?? response.data ?? null;
}

export async function saveMyBankAccount(payload) {
  const response = await API.put("/profiles/me/bank-account", payload);
  const data = response.data ?? {};
  return {
    ...(data.bankAccount ?? data),
    message: data.message ?? data.alert ?? "Bank account details saved.",
    alert: data.alert ?? data.message ?? "Bank account details saved.",
    success: data.success ?? true,
  };
}
