import React, { useEffect, useMemo, useRef, useState } from "react";
import { fetchBanks } from "../../../src/api/banksApi";
import {
  fetchMyBankAccount,
  saveMyBankAccount,
} from "../../../src/api/profilesApi";
import { getApiErrorMessage, getApiSuccessMessage } from "../../../src/api/authApi";

const inputClass =
  "w-full px-4 py-2 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500";

/**
 * Payout bank details — Bank name is a searchable autocomplete dropdown
 * fed by GET /api/banks (LINQ over BANK_MASTER).
 */
export default function BankDetailsForm({ embedded = false, title = null }) {
  const [banks, setBanks] = useState([]);
  const [form, setForm] = useState({
    accountTitle: "",
    bankName: "",
    accountNumber: "",
    iban: "",
  });
  const [bankQuery, setBankQuery] = useState("");
  const [bankOpen, setBankOpen] = useState(false);
  const [highlight, setHighlight] = useState(0);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [isLocked, setIsLocked] = useState(false);
  const bankWrapRef = useRef(null);
  const listRef = useRef(null);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      setLoading(true);
      setError("");
      try {
        const [bankRows, account] = await Promise.all([
          fetchBanks(),
          fetchMyBankAccount().catch(() => null),
        ]);
        if (cancelled) {
          return;
        }
        setBanks(Array.isArray(bankRows) ? bankRows : []);
        if (account) {
          const name = account.bankName ?? "";
          setForm({
            accountTitle: account.accountTitle ?? "",
            bankName: name,
            accountNumber: account.accountNumber ?? "",
            iban: account.iban ?? "",
          });
          setBankQuery(name);
          setIsLocked(Boolean(account.isLocked));
        }
      } catch (err) {
        if (!cancelled) {
          setError(getApiErrorMessage(err, "Unable to load bank details."));
        }
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    const onDocClick = (e) => {
      if (bankWrapRef.current && !bankWrapRef.current.contains(e.target)) {
        setBankOpen(false);
        setBankQuery(form.bankName);
      }
    };
    document.addEventListener("mousedown", onDocClick);
    return () => document.removeEventListener("mousedown", onDocClick);
  }, [form.bankName]);

  const filteredBanks = useMemo(() => {
    const q = bankQuery.trim().toLowerCase();
    if (!q || form.bankName === bankQuery) {
      return banks;
    }
    return banks.filter((b) => (b.bankName || "").toLowerCase().includes(q));
  }, [banks, bankQuery, form.bankName]);

  useEffect(() => {
    setHighlight(0);
  }, [bankQuery, bankOpen]);

  useEffect(() => {
    if (!bankOpen || !listRef.current) {
      return;
    }
    const el = listRef.current.querySelector(`[data-bank-idx="${highlight}"]`);
    el?.scrollIntoView({ block: "nearest" });
  }, [highlight, bankOpen]);

  const handleChange = (e) => {
    const { name, value } = e.target;
    setForm((prev) => ({ ...prev, [name]: value }));
    setError("");
    setSuccess("");
  };

  const selectBank = (name) => {
    setForm((prev) => ({ ...prev, bankName: name }));
    setBankQuery(name);
    setBankOpen(false);
    setError("");
    setSuccess("");
  };

  const openBankList = () => {
    setBankOpen(true);
    setHighlight(0);
  };

  const handleBankKeyDown = (e) => {
    if (e.key === "Escape") {
      setBankOpen(false);
      setBankQuery(form.bankName);
      return;
    }
    if (e.key === "ArrowDown") {
      e.preventDefault();
      if (!bankOpen) {
        openBankList();
        return;
      }
      setHighlight((i) => Math.min(i + 1, Math.max(filteredBanks.length - 1, 0)));
      return;
    }
    if (e.key === "ArrowUp") {
      e.preventDefault();
      setHighlight((i) => Math.max(i - 1, 0));
      return;
    }
    if (e.key === "Enter" && bankOpen && filteredBanks[highlight]) {
      e.preventDefault();
      selectBank(filteredBanks[highlight].bankName);
    }
  };

  const handleSubmit = async (e) => {
    e?.preventDefault?.();
    const chosen = form.bankName.trim();
    if (!chosen || !banks.some((b) => b.bankName === chosen)) {
      setError("Please select a bank from the dropdown list.");
      openBankList();
      return;
    }
    setSaving(true);
    setError("");
    setSuccess("");
    try {
      const result = await saveMyBankAccount({
        accountTitle: form.accountTitle.trim(),
        bankName: chosen,
        accountNumber: form.accountNumber.trim(),
        iban: form.iban.trim(),
      });
      setSuccess(getApiSuccessMessage(result, "Bank account details saved."));
      setIsLocked(Boolean(result?.isLocked ?? result?.account?.isLocked ?? true));
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to save bank details."));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return <p className="text-sm text-slate-500">Loading payout details…</p>;
  }

  const readOnly = isLocked;
  const fieldClass = readOnly
    ? `${inputClass} bg-slate-50 text-slate-700 cursor-not-allowed`
    : inputClass;

  const Wrapper = embedded ? "div" : "form";
  const wrapperProps = embedded
    ? { className: "space-y-4", autoComplete: "off" }
    : { onSubmit: handleSubmit, className: "space-y-4", autoComplete: "off" };

  return (
    <Wrapper {...wrapperProps}>
      {title ? <h3 className="text-sm font-semibold text-slate-900">{title}</h3> : null}
      <p className="text-sm text-slate-500">
        Payout details are private and never shown on your public profile.
        {embedded
          ? " Save them here so entrepreneurs can pay you after booking a session."
          : ""}
      </p>

      {isLocked && (
        <p className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-900">
          Bank details are locked after first save. Contact admin to change.
        </p>
      )}

      <div>
        <label className="mb-2 block text-sm font-medium text-slate-900">
          Account title <span className="text-red-500">*</span>
        </label>
        <input
          name="accountTitle"
          required
          readOnly={readOnly}
          disabled={readOnly}
          value={form.accountTitle}
          onChange={handleChange}
          className={fieldClass}
        />
      </div>

      <div ref={bankWrapRef} className="relative">
        <label className="mb-2 block text-sm font-medium text-slate-900">
          Bank name <span className="text-red-500">*</span>
        </label>
        <div className="relative">
          <input
            type="text"
            role="combobox"
            aria-expanded={bankOpen}
            aria-autocomplete="list"
            aria-controls="bank-name-list"
            aria-required="true"
            autoComplete="off"
            placeholder={
              banks.length ? "Type to search banks…" : "No banks loaded"
            }
            value={bankQuery}
            disabled={readOnly || !banks.length}
            readOnly={readOnly}
            onChange={(e) => {
              if (readOnly) return;
              setBankQuery(e.target.value);
              setForm((prev) => ({ ...prev, bankName: "" }));
              setBankOpen(true);
              setError("");
              setSuccess("");
            }}
            onFocus={readOnly ? undefined : openBankList}
            onClick={readOnly ? undefined : openBankList}
            onKeyDown={readOnly ? undefined : handleBankKeyDown}
            className={`${fieldClass} pr-10`}
          />
          <button
            type="button"
            tabIndex={-1}
            aria-label="Toggle bank list"
            disabled={readOnly || !banks.length}
            className="absolute inset-y-0 right-0 flex w-10 items-center justify-center text-slate-500 hover:text-slate-800 disabled:opacity-40"
            onMouseDown={(e) => e.preventDefault()}
            onClick={() => {
              if (bankOpen) {
                setBankOpen(false);
                setBankQuery(form.bankName);
              } else {
                openBankList();
              }
            }}
          >
            <svg
              xmlns="http://www.w3.org/2000/svg"
              viewBox="0 0 20 20"
              fill="currentColor"
              className={`h-5 w-5 transition ${bankOpen ? "rotate-180" : ""}`}
            >
              <path
                fillRule="evenodd"
                d="M5.23 7.21a.75.75 0 011.06.02L10 11.168l3.71-3.938a.75.75 0 111.08 1.04l-4.25 4.5a.75.75 0 01-1.08 0l-4.25-4.5a.75.75 0 01.02-1.06z"
                clipRule="evenodd"
              />
            </svg>
          </button>
        </div>
        <input type="hidden" name="bankName" value={form.bankName} />

        {!banks.length && (
          <p className="mt-1 text-xs text-amber-600">
            Bank list is empty. Add rows to BANK_MASTER, then refresh.
          </p>
        )}

        {!readOnly && bankOpen && banks.length > 0 && (
          <ul
            id="bank-name-list"
            ref={listRef}
            role="listbox"
            className="absolute z-30 mt-1 max-h-60 w-full overflow-auto rounded-lg border border-slate-200 bg-white py-1 shadow-lg"
          >
            {filteredBanks.length === 0 ? (
              <li className="px-4 py-2 text-sm text-slate-500">No matching banks</li>
            ) : (
              filteredBanks.map((b, idx) => {
                const selected = form.bankName === b.bankName;
                const active = idx === highlight;
                return (
                  <li
                    key={b.bankId ?? b.bankName}
                    role="option"
                    aria-selected={selected}
                    data-bank-idx={idx}
                  >
                    <button
                      type="button"
                      className={`w-full px-4 py-2 text-left text-sm ${
                        active || selected
                          ? "bg-blue-50 text-blue-700"
                          : "text-slate-800 hover:bg-slate-100"
                      }`}
                      onMouseEnter={() => setHighlight(idx)}
                      onMouseDown={(e) => e.preventDefault()}
                      onClick={() => selectBank(b.bankName)}
                    >
                      {b.bankName}
                    </button>
                  </li>
                );
              })
            )}
          </ul>
        )}
      </div>

      <div>
        <label className="mb-2 block text-sm font-medium text-slate-900">
          Account number <span className="text-red-500">*</span>
        </label>
        <input
          name="accountNumber"
          required
          readOnly={readOnly}
          disabled={readOnly}
          value={form.accountNumber}
          onChange={handleChange}
          className={fieldClass}
          inputMode="numeric"
        />
      </div>

      <div>
        <label className="mb-2 block text-sm font-medium text-slate-900">
          IBAN <span className="text-red-500">*</span>
        </label>
        <input
          name="iban"
          required
          readOnly={readOnly}
          disabled={readOnly}
          value={form.iban}
          onChange={handleChange}
          className={fieldClass}
          placeholder="PK00XXXX…"
        />
      </div>

      {error && <p className="text-sm text-red-600">{error}</p>}
      {success && <p className="text-sm text-green-600">{success}</p>}

      {!isLocked && (
        <button
          type={embedded ? "button" : "submit"}
          disabled={saving}
          onClick={embedded ? handleSubmit : undefined}
          className="rounded-lg bg-blue-500 px-4 py-2 text-white transition hover:bg-blue-600 disabled:bg-slate-400"
        >
          {saving ? "Saving…" : "Save bank details"}
        </button>
      )}
    </Wrapper>
  );
}
