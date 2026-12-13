import React, { useCallback, useEffect, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { resolveMediaUrl } from "../../utils/profileUtils";

const MIN_ZOOM = 1;
const MAX_ZOOM = 4;
const ZOOM_STEP = 0.5;
const SWIPE_PX = 50;

/** Normalise image inputs (urls or { imageUrl } objects) into resolved absolute urls. */
export function toImageUrls(images) {
  return (images ?? [])
    .map((img) => resolveMediaUrl(typeof img === "string" ? img : img?.imageUrl))
    .filter(Boolean);
}

function ChevronLeft() {
  return (
    <svg viewBox="0 0 20 20" fill="currentColor" className="h-5 w-5" aria-hidden="true">
      <path
        fillRule="evenodd"
        d="M12.7 5.3a1 1 0 010 1.4L9.4 10l3.3 3.3a1 1 0 11-1.4 1.4l-4-4a1 1 0 010-1.4l4-4a1 1 0 011.4 0z"
        clipRule="evenodd"
      />
    </svg>
  );
}

function ChevronRight() {
  return (
    <svg viewBox="0 0 20 20" fill="currentColor" className="h-5 w-5" aria-hidden="true">
      <path
        fillRule="evenodd"
        d="M7.3 14.7a1 1 0 010-1.4L10.6 10 7.3 6.7a1 1 0 111.4-1.4l4 4a1 1 0 010 1.4l-4 4a1 1 0 01-1.4 0z"
        clipRule="evenodd"
      />
    </svg>
  );
}

const roundBtn =
  "flex h-10 w-10 items-center justify-center rounded-full bg-white/90 text-slate-800 shadow hover:bg-white focus:outline-none focus:ring-2 focus:ring-blue-400 disabled:cursor-not-allowed disabled:opacity-40";

function Thumbnails({ urls, name, index, onSelect, dark = false }) {
  if (urls.length < 2) {
    return null;
  }
  return (
    <div
      className="flex gap-2 overflow-x-auto pb-1"
      role="tablist"
      aria-label="Product image thumbnails"
    >
      {urls.map((url, i) => (
        <button
          key={`${url}-${i}`}
          type="button"
          role="tab"
          aria-selected={i === index}
          aria-label={`Show image ${i + 1} of ${urls.length}`}
          onClick={() => onSelect(i)}
          className={`h-14 w-14 shrink-0 overflow-hidden rounded-lg border-2 bg-slate-100 sm:h-16 sm:w-16 ${
            i === index
              ? "border-blue-500"
              : dark
                ? "border-transparent opacity-70 hover:opacity-100"
                : "border-slate-200 hover:border-slate-400"
          }`}
        >
          <img src={url} alt={`${name} thumbnail ${i + 1}`} className="h-full w-full object-cover" />
        </button>
      ))}
    </div>
  );
}

/**
 * Full-screen image viewer: large image, previous/next, zoom in/out, thumbnails, close.
 * Keyboard: ← → navigate, + / - zoom, Esc closes. Touch: swipe to navigate, scroll to pan when zoomed.
 */
export function ImageLightbox({ urls, name = "Product", startIndex = 0, onClose }) {
  const [index, setIndex] = useState(startIndex);
  const [zoom, setZoom] = useState(MIN_ZOOM);
  const touchStartX = useRef(null);
  const count = urls.length;

  const go = useCallback(
    (delta) => {
      if (count < 2) {
        return;
      }
      setZoom(MIN_ZOOM);
      setIndex((current) => (current + delta + count) % count);
    },
    [count]
  );

  const changeZoom = useCallback((delta) => {
    setZoom((z) => Math.min(MAX_ZOOM, Math.max(MIN_ZOOM, Number((z + delta).toFixed(2)))));
  }, []);

  useEffect(() => {
    const onKey = (e) => {
      if (e.key === "Escape") onClose?.();
      else if (e.key === "ArrowLeft") go(-1);
      else if (e.key === "ArrowRight") go(1);
      else if (e.key === "+" || e.key === "=") changeZoom(ZOOM_STEP);
      else if (e.key === "-" || e.key === "_") changeZoom(-ZOOM_STEP);
    };
    window.addEventListener("keydown", onKey);
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => {
      window.removeEventListener("keydown", onKey);
      document.body.style.overflow = previousOverflow;
    };
  }, [changeZoom, go, onClose]);

  if (count === 0) {
    return null;
  }

  const onTouchStart = (e) => {
    touchStartX.current = e.touches[0]?.clientX ?? null;
  };
  const onTouchEnd = (e) => {
    const start = touchStartX.current;
    touchStartX.current = null;
    if (start == null || zoom > MIN_ZOOM) {
      return;
    }
    const dx = (e.changedTouches[0]?.clientX ?? start) - start;
    if (Math.abs(dx) >= SWIPE_PX) {
      go(dx > 0 ? -1 : 1);
    }
  };

  const viewer = (
    <div
      className="fixed inset-0 z-[100] flex flex-col bg-slate-950/95"
      role="dialog"
      aria-modal="true"
      aria-label={`${name} images`}
      data-image-lightbox
    >
      <div className="flex items-center justify-between gap-3 px-3 py-3 text-white sm:px-5">
        <p className="min-w-0 truncate text-sm font-medium">
          {name}
          {count > 1 && (
            <span className="ml-2 text-xs font-normal text-slate-300">
              {index + 1} / {count}
            </span>
          )}
        </p>
        <div className="flex shrink-0 items-center gap-2">
          <button
            type="button"
            className={roundBtn}
            onClick={() => changeZoom(-ZOOM_STEP)}
            disabled={zoom <= MIN_ZOOM}
            aria-label="Zoom out"
          >
            <span aria-hidden="true" className="text-xl leading-none">
              −
            </span>
          </button>
          <span className="w-12 text-center text-xs tabular-nums text-slate-200">
            {Math.round(zoom * 100)}%
          </span>
          <button
            type="button"
            className={roundBtn}
            onClick={() => changeZoom(ZOOM_STEP)}
            disabled={zoom >= MAX_ZOOM}
            aria-label="Zoom in"
          >
            <span aria-hidden="true" className="text-xl leading-none">
              +
            </span>
          </button>
          <button
            type="button"
            className={roundBtn}
            onClick={onClose}
            aria-label="Close image viewer"
            autoFocus
          >
            <span aria-hidden="true" className="text-xl leading-none">
              ×
            </span>
          </button>
        </div>
      </div>

      <div
        className="relative min-h-0 flex-1"
        onTouchStart={onTouchStart}
        onTouchEnd={onTouchEnd}
      >
        <div
          className={`absolute inset-0 overflow-auto ${
            zoom > MIN_ZOOM ? "" : "flex items-center justify-center"
          }`}
        >
          <img
            key={urls[index]}
            src={urls[index]}
            alt={`${name} — image ${index + 1}`}
            draggable={false}
            onDoubleClick={() => setZoom((z) => (z > MIN_ZOOM ? MIN_ZOOM : 2))}
            style={zoom > MIN_ZOOM ? { width: `${zoom * 100}%`, maxWidth: "none" } : undefined}
            className={`select-none ${
              zoom > MIN_ZOOM ? "h-auto cursor-zoom-out" : "max-h-full max-w-full cursor-zoom-in object-contain"
            }`}
          />
        </div>

        {count > 1 && (
          <>
            <button
              type="button"
              onClick={() => go(-1)}
              aria-label="Previous image"
              className={`${roundBtn} absolute left-2 top-1/2 -translate-y-1/2 sm:left-4`}
            >
              <ChevronLeft />
            </button>
            <button
              type="button"
              onClick={() => go(1)}
              aria-label="Next image"
              className={`${roundBtn} absolute right-2 top-1/2 -translate-y-1/2 sm:right-4`}
            >
              <ChevronRight />
            </button>
          </>
        )}
      </div>

      {count > 1 && (
        <div className="px-3 pb-4 pt-2 sm:px-5">
          <Thumbnails
            urls={urls}
            name={name}
            index={index}
            dark
            onSelect={(i) => {
              setZoom(MIN_ZOOM);
              setIndex(i);
            }}
          />
        </div>
      )}
    </div>
  );

  return createPortal(viewer, document.body);
}

/**
 * Inline gallery used on the product detail view: big preview, prev/next, thumbnails.
 * Clicking the preview opens the full-screen {@link ImageLightbox} (zoom, swipe, keyboard).
 */
export default function ProductImageGallery({ images, name = "Product", className = "" }) {
  const urls = toImageUrls(images);
  const [selected, setSelected] = useState(0);
  const [lightboxOpen, setLightboxOpen] = useState(false);
  const index = selected < urls.length ? selected : 0;
  const setIndex = setSelected;

  if (urls.length === 0) {
    return (
      <div
        className={`flex aspect-square w-full items-center justify-center rounded-xl bg-slate-100 text-sm text-slate-500 ${className}`}
      >
        No image available
      </div>
    );
  }

  const step = (delta) => setIndex((index + delta + urls.length) % urls.length);

  return (
    <div className={`space-y-3 ${className}`}>
      <div className="group relative overflow-hidden rounded-xl border border-slate-200 bg-slate-50">
        <button
          type="button"
          onClick={() => setLightboxOpen(true)}
          aria-label="Open image viewer"
          className="block aspect-square w-full cursor-zoom-in focus:outline-none focus:ring-2 focus:ring-blue-300"
        >
          <img
            src={urls[index]}
            alt={`${name} — image ${index + 1}`}
            className="h-full w-full object-contain"
          />
        </button>
        <span className="pointer-events-none absolute bottom-2 right-2 rounded-full bg-slate-900/70 px-2.5 py-1 text-[11px] font-medium text-white">
          Tap to zoom
        </span>
        {urls.length > 1 && (
          <>
            <button
              type="button"
              onClick={() => step(-1)}
              aria-label="Previous image"
              className={`${roundBtn} absolute left-2 top-1/2 -translate-y-1/2`}
            >
              <ChevronLeft />
            </button>
            <button
              type="button"
              onClick={() => step(1)}
              aria-label="Next image"
              className={`${roundBtn} absolute right-2 top-1/2 -translate-y-1/2`}
            >
              <ChevronRight />
            </button>
          </>
        )}
      </div>

      <Thumbnails urls={urls} name={name} index={index} onSelect={setIndex} />

      {lightboxOpen && (
        <ImageLightbox
          urls={urls}
          name={name}
          startIndex={index}
          onClose={() => setLightboxOpen(false)}
        />
      )}
    </div>
  );
}
