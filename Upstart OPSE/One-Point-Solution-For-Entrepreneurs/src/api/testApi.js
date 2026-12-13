import API from "./api";

export const testBackend = () => {
  return API.get("/test", { skipBusy: true });
};