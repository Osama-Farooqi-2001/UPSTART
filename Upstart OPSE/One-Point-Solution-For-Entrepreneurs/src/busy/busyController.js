/**
 * Global busy/loading controller.
 * Tracks nested API work + UI interaction so the overlay stays up until
 * the process finishes (and never looks "hung" with no feedback).
 */

const listeners = new Set();
let pendingRequests = 0;
let interactionActive = false;
let interactionTimer = null;
let interactionIdleTimer = null;
let visible = false;
let showTimer = null;

const SHOW_DELAY_MS = 120;
/** If a click never starts an API call, drop the interaction busy quickly. */
const INTERACTION_IDLE_MS = 700;
/** Hard safety cap so the overlay cannot stick forever. */
const INTERACTION_FALLBACK_MS = 20_000;

function emit() {
  const next = pendingRequests > 0 || interactionActive;
  if (next === visible) {
    listeners.forEach((fn) => fn(visible));
    return;
  }

  if (next) {
    if (showTimer) {
      return;
    }
    showTimer = window.setTimeout(() => {
      showTimer = null;
      visible = true;
      listeners.forEach((fn) => fn(visible));
    }, SHOW_DELAY_MS);
  } else {
    if (showTimer) {
      window.clearTimeout(showTimer);
      showTimer = null;
    }
    visible = false;
    listeners.forEach((fn) => fn(visible));
  }
}

export function subscribeBusy(listener) {
  listeners.add(listener);
  listener(visible);
  return () => listeners.delete(listener);
}

export function isBusyVisible() {
  return visible;
}

export function beginBusyRequest() {
  pendingRequests += 1;
  if (interactionIdleTimer) {
    window.clearTimeout(interactionIdleTimer);
    interactionIdleTimer = null;
  }
  emit();
}

export function endBusyRequest() {
  pendingRequests = Math.max(0, pendingRequests - 1);
  if (pendingRequests === 0) {
    interactionActive = false;
    if (interactionTimer) {
      window.clearTimeout(interactionTimer);
      interactionTimer = null;
    }
    if (interactionIdleTimer) {
      window.clearTimeout(interactionIdleTimer);
      interactionIdleTimer = null;
    }
  }
  emit();
}

/** Mark that the user started an action (button / submit). */
export function beginBusyInteraction() {
  interactionActive = true;
  if (interactionTimer) {
    window.clearTimeout(interactionTimer);
  }
  if (interactionIdleTimer) {
    window.clearTimeout(interactionIdleTimer);
  }
  interactionTimer = window.setTimeout(() => {
    interactionActive = false;
    interactionTimer = null;
    emit();
  }, INTERACTION_FALLBACK_MS);
  // No API yet → clear soon so toggling UI controls does not stick the overlay.
  interactionIdleTimer = window.setTimeout(() => {
    interactionIdleTimer = null;
    if (pendingRequests === 0) {
      interactionActive = false;
      if (interactionTimer) {
        window.clearTimeout(interactionTimer);
        interactionTimer = null;
      }
      emit();
    }
  }, INTERACTION_IDLE_MS);
  emit();
}

export function endBusyInteraction() {
  interactionActive = false;
  if (interactionTimer) {
    window.clearTimeout(interactionTimer);
    interactionTimer = null;
  }
  if (interactionIdleTimer) {
    window.clearTimeout(interactionIdleTimer);
    interactionIdleTimer = null;
  }
  emit();
}

/**
 * Run an async fn under the global overlay (for non-axios work).
 * Always clears, even when the fn throws.
 */
export async function withBusy(fn) {
  beginBusyInteraction();
  beginBusyRequest();
  try {
    return await fn();
  } finally {
    endBusyRequest();
    endBusyInteraction();
  }
}

function isBusyExemptTarget(el) {
  if (!el || typeof el.closest !== "function") {
    return true;
  }
  return Boolean(
    el.closest("[data-busy='false']") ||
      el.closest("[data-no-busy]") ||
      el.closest("a[href^='#']")
  );
}

function isImmediateBusyTarget(el) {
  if (!el || typeof el.closest !== "function") {
    return null;
  }

  // Explicit opt-in for non-submit controls that kick off work.
  const forced = el.closest("[data-busy='true']");
  if (forced) {
    return forced;
  }

  const submitInput = el.closest("input[type='submit']");
  if (submitInput) {
    return submitInput;
  }

  const button = el.closest("button");
  if (!button) {
    return null;
  }

  // Default <button> in a form is submit; type="button" is for UI toggles / nav.
  const type = (button.getAttribute("type") || "submit").toLowerCase();
  if (type === "submit") {
    return button;
  }

  return null;
}

/** Capture submit / explicit busy clicks so the overlay appears immediately. */
export function installBusyClickCapture() {
  if (typeof document === "undefined") {
    return () => {};
  }

  const onPointerDown = (event) => {
    if (event.button != null && event.button !== 0) {
      return;
    }
    const target = event.target;
    if (isBusyExemptTarget(target)) {
      return;
    }
    const action = isImmediateBusyTarget(target);
    if (!action || action.disabled || action.getAttribute("aria-disabled") === "true") {
      return;
    }
    beginBusyInteraction();
  };

  const onSubmit = (event) => {
    if (isBusyExemptTarget(event.target)) {
      return;
    }
    beginBusyInteraction();
  };

  document.addEventListener("pointerdown", onPointerDown, true);
  document.addEventListener("submit", onSubmit, true);

  return () => {
    document.removeEventListener("pointerdown", onPointerDown, true);
    document.removeEventListener("submit", onSubmit, true);
  };
}
