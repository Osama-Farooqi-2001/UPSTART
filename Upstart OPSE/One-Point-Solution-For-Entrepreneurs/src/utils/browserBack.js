/**
 * Go back one step in browser history (same as the browser Back button).
 */
export function goBack(navigate, fallback = "/") {
  if (typeof window !== "undefined" && window.history.length > 1) {
    navigate(-1);
  } else if (fallback) {
    navigate(fallback);
  }
}
