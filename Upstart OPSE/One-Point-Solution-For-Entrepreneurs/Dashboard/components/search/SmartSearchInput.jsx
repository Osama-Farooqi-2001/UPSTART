import React, { useEffect, useId, useRef, useState } from "react";
import useDebouncedValue from "../../../src/hooks/useDebouncedValue";
import { universalSuggest, useSearchDebounceMs } from "../../../src/api/universalSearchApi";

const ENTITY_LABELS = {
  product: "Product",
  vendor: "Vendor",
  mentor: "Mentor",
  marketing: "Marketing",
  courier: "Courier",
  service: "Service",
  category: "Category",
  provider: "Provider",
  user: "User",
};

/**
 * Reusable Smart Search input with debounced universal suggestions.
 * Keeps existing page layouts — drop-in upgrade for ordinary search boxes.
 */
export default function SmartSearchInput({
  value,
  onChange,
  onSubmit,
  onPickSuggestion,
  placeholder = "Search…",
  types = "",
  role = "",
  category = "",
  domain = "",
  className = "",
  inputClassName = "",
  showSuggestions = true,
  minChars = 2,
  "aria-label": ariaLabel = "Search",
}) {
  const listId = useId();
  const wrapRef = useRef(null);
  const [open, setOpen] = useState(false);
  const [loading, setLoading] = useState(false);
  const [suggestions, setSuggestions] = useState([]);
  const debounceMs = useSearchDebounceMs();
  const debounced = useDebouncedValue(value, debounceMs);

  useEffect(() => {
    if (!showSuggestions) return undefined;
    const q = String(debounced || "").trim();
    if (q.length < minChars) {
      setSuggestions([]);
      return undefined;
    }

    let cancelled = false;
    setLoading(true);
    universalSuggest({ query: q, types, role, category, domain })
      .then((rows) => {
        if (!cancelled) setSuggestions(rows.slice(0, 8));
      })
      .catch(() => {
        if (!cancelled) setSuggestions([]);
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [debounced, types, role, category, domain, showSuggestions, minChars]);

  useEffect(() => {
    const onDoc = (e) => {
      if (!wrapRef.current?.contains(e.target)) setOpen(false);
    };
    document.addEventListener("mousedown", onDoc);
    return () => document.removeEventListener("mousedown", onDoc);
  }, []);

  const handleSubmit = (e) => {
    e?.preventDefault?.();
    setOpen(false);
    onSubmit?.(String(value || "").trim());
  };

  const pick = (item) => {
    const label = item.label ?? item.Label ?? item.title ?? "";
    onChange?.(label);
    setOpen(false);
    onPickSuggestion?.(item);
  };

  return (
    <div ref={wrapRef} className={`relative ${className}`}>
      <form onSubmit={handleSubmit} className="flex gap-2">
        <input
          type="search"
          value={value}
          aria-label={ariaLabel}
          aria-autocomplete="list"
          aria-controls={listId}
          aria-expanded={open && suggestions.length > 0}
          placeholder={placeholder}
          autoComplete="off"
          onFocus={() => setOpen(true)}
          onChange={(e) => {
            onChange?.(e.target.value);
            setOpen(true);
          }}
          className={
            inputClassName ||
            "w-full rounded-xl border border-slate-300 px-4 py-2 text-sm text-slate-900"
          }
        />
        {onSubmit && (
          <button
            type="submit"
            className="shrink-0 rounded-xl bg-slate-800 px-3 py-2 text-sm font-semibold text-white hover:bg-slate-700"
          >
            Search
          </button>
        )}
      </form>

      {showSuggestions && open && (loading || suggestions.length > 0) && (
        <ul
          id={listId}
          role="listbox"
          className="absolute z-30 mt-1 max-h-72 w-full overflow-auto rounded-xl border border-slate-200 bg-white py-1 shadow-lg"
        >
          {loading && suggestions.length === 0 && (
            <li className="px-3 py-2 text-sm text-slate-500">Searching…</li>
          )}
          {suggestions.map((item) => {
            const id = item.id ?? item.Id;
            const label = item.label ?? item.Label ?? item.title ?? "Result";
            const entity = (item.entityType ?? item.EntityType ?? "").toLowerCase();
            const entityLabel = ENTITY_LABELS[entity] || entity || "Result";
            return (
              <li key={`${entity}-${id}`}>
                <button
                  type="button"
                  role="option"
                  className="flex w-full items-start justify-between gap-3 px-3 py-2 text-left text-sm hover:bg-slate-50"
                  onMouseDown={(e) => e.preventDefault()}
                  onClick={() => pick(item)}
                >
                  <span className="min-w-0">
                    <span className="block truncate font-medium text-slate-900">{label}</span>
                    {(item.category || item.Category) && (
                      <span className="block truncate text-xs text-slate-500">
                        {item.category || item.Category}
                      </span>
                    )}
                  </span>
                  <span className="shrink-0 rounded-full bg-slate-100 px-2 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-slate-600">
                    {entityLabel}
                    {(item.isBestSeller || item.IsBestSeller) ? " ★" : ""}
                  </span>
                </button>
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}
