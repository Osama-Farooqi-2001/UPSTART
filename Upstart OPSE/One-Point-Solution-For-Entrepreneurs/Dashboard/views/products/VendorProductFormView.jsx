import React, { useEffect, useMemo, useState } from "react";
import PageHeader from "../../components/common/PageHeader";
import { PERMISSIONS } from "../../constants/permissions";
import { getApiErrorMessage } from "../../../src/api/authApi";
import {
  createVendorProduct,
  deleteVendorProductImage,
  fetchProductBrands,
  fetchProductCategories,
  fetchVendorProduct,
  reorderVendorProductImages,
  submitVendorProduct,
  updateVendorProduct,
  updateVendorProductImage,
  uploadVendorProductImages,
  upsertProductVariant,
  deleteProductVariant,
} from "../../../src/api/vendorProductsApi";
import { resolveMediaUrl } from "../../../src/utils/profileUtils";
import { fetchProductUnits } from "../../../src/api/marketplaceApi";
import { PRODUCT_UNITS } from "../../../src/constants/productUnits";

const STEPS = [
  "Basic",
  "Images",
  "Pricing",
  "Inventory",
  "Shipping",
  "Specs/SEO",
  "Variants",
  "Review",
];

const emptyForm = {
  name: "",
  slug: "",
  shortDescription: "",
  description: "",
  productType: "Simple",
  categoryId: "",
  subcategoryId: "",
  brandId: "",
  sku: "",
  barcode: "",
  tags: "",
  searchKeywords: "",
  price: "",
  salePrice: "",
  costPrice: "",
  wholesalePrice: "",
  currency: "PKR",
  taxRate: "",
  saleStartAt: "",
  saleEndAt: "",
  initialQuantity: "0",
  currentQuantity: "0",
  stockThreshold: "10",
  allowBackorders: false,
  manageStock: true,
  unitOfMeasure: "",
  isBestSeller: false,
  weight: "",
  weightUnit: "kg",
  length: "",
  width: "",
  height: "",
  dimensionUnit: "cm",
  shippingRequired: true,
  freeShipping: false,
  shippingClass: "",
  processingTimeDays: "",
  seoTitle: "",
  seoDescription: "",
  seoKeywords: "",
  canonicalUrl: "",
  specificationsJson: "",
};

function slugify(name) {
  return String(name || "")
    .trim()
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "")
    .slice(0, 120);
}

function toLocalInput(iso) {
  if (!iso) return "";
  try {
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return "";
    const pad = (n) => String(n).padStart(2, "0");
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
  } catch {
    return "";
  }
}

function numOrNull(value) {
  if (value === "" || value == null) return null;
  const n = Number(value);
  return Number.isNaN(n) ? null : n;
}

function numOrUndefined(value) {
  const n = numOrNull(value);
  return n;
}

function productToForm(p) {
  return {
    name: p.name ?? "",
    slug: p.slug ?? "",
    shortDescription: p.shortDescription ?? "",
    description: p.description ?? "",
    productType: p.productType || "Simple",
    categoryId: p.categoryId != null ? String(p.categoryId) : "",
    subcategoryId: p.subcategoryId != null ? String(p.subcategoryId) : "",
    brandId: p.brandId != null ? String(p.brandId) : "",
    sku: p.sku ?? "",
    barcode: p.barcode ?? "",
    tags: p.tags ?? "",
    searchKeywords: p.searchKeywords ?? "",
    price: p.price != null ? String(p.price) : "",
    salePrice: p.salePrice != null ? String(p.salePrice) : "",
    costPrice: p.costPrice != null ? String(p.costPrice) : "",
    wholesalePrice: p.wholesalePrice != null ? String(p.wholesalePrice) : "",
    currency: p.currency || "PKR",
    taxRate: p.taxRate != null ? String(p.taxRate) : "",
    saleStartAt: toLocalInput(p.saleStartAt),
    saleEndAt: toLocalInput(p.saleEndAt),
    initialQuantity: String(p.initialQuantity ?? 0),
    currentQuantity: String(p.currentQuantity ?? 0),
    stockThreshold: String(p.stockThreshold ?? 10),
    allowBackorders: Boolean(p.allowBackorders),
    manageStock: p.manageStock !== false,
    unitOfMeasure: p.unitOfMeasure ?? "",
    isBestSeller: Boolean(p.isBestSeller),
    weight: p.weight != null ? String(p.weight) : "",
    weightUnit: p.weightUnit || "kg",
    length: p.length != null ? String(p.length) : "",
    width: p.width != null ? String(p.width) : "",
    height: p.height != null ? String(p.height) : "",
    dimensionUnit: p.dimensionUnit || "cm",
    shippingRequired: p.shippingRequired !== false,
    freeShipping: Boolean(p.freeShipping),
    shippingClass: p.shippingClass ?? "",
    processingTimeDays: p.processingTimeDays != null ? String(p.processingTimeDays) : "",
    seoTitle: p.seoTitle ?? "",
    seoDescription: p.seoDescription ?? "",
    seoKeywords: p.seoKeywords ?? "",
    canonicalUrl: p.canonicalUrl ?? "",
    specificationsJson: p.specificationsJson ?? "",
  };
}

function buildPayload(form, { includeStock = false } = {}) {
  const payload = {
    name: form.name.trim(),
    slug: form.slug.trim() || undefined,
    shortDescription: form.shortDescription.trim() || undefined,
    description: form.description.trim() || undefined,
    productType: form.productType || "Simple",
    categoryId: form.categoryId ? Number(form.categoryId) : null,
    subcategoryId: form.subcategoryId ? Number(form.subcategoryId) : null,
    brandId: form.brandId ? Number(form.brandId) : null,
    sku: form.sku.trim() || undefined,
    barcode: form.barcode.trim() || undefined,
    tags: form.tags.trim() || undefined,
    searchKeywords: form.searchKeywords.trim() || undefined,
    price: Number(form.price) || 0,
    salePrice: numOrUndefined(form.salePrice),
    costPrice: numOrUndefined(form.costPrice),
    wholesalePrice: numOrUndefined(form.wholesalePrice),
    currency: form.currency || "PKR",
    taxRate: numOrUndefined(form.taxRate),
    saleStartAt: form.saleStartAt ? new Date(form.saleStartAt).toISOString() : null,
    saleEndAt: form.saleEndAt ? new Date(form.saleEndAt).toISOString() : null,
    stockThreshold: Number(form.stockThreshold) || 10,
    allowBackorders: Boolean(form.allowBackorders),
    manageStock: Boolean(form.manageStock),
    unitOfMeasure: form.unitOfMeasure.trim() || undefined,
    isBestSeller: Boolean(form.isBestSeller),
    weight: numOrUndefined(form.weight),
    weightUnit: form.weightUnit || undefined,
    length: numOrUndefined(form.length),
    width: numOrUndefined(form.width),
    height: numOrUndefined(form.height),
    dimensionUnit: form.dimensionUnit || undefined,
    shippingRequired: Boolean(form.shippingRequired),
    freeShipping: Boolean(form.freeShipping),
    shippingClass: form.shippingClass.trim() || undefined,
    processingTimeDays: form.processingTimeDays ? Number(form.processingTimeDays) : null,
    seoTitle: form.seoTitle.trim() || undefined,
    seoDescription: form.seoDescription.trim() || undefined,
    seoKeywords: form.seoKeywords.trim() || undefined,
    canonicalUrl: form.canonicalUrl.trim() || undefined,
    specificationsJson: form.specificationsJson.trim() || undefined,
  };

  if (includeStock) {
    payload.initialQuantity = Math.max(0, Number(form.initialQuantity) || 0);
    payload.currentQuantity = Math.max(0, Number(form.currentQuantity) || 0);
  }

  return payload;
}

const inputClass =
  "mt-1 w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";
const labelClass = "block text-sm font-medium text-slate-700";

export default function VendorProductFormView({
  auth,
  viewParams = {},
  onNavigate,
  navigateToView,
}) {
  const canManage = Boolean(auth?.hasPermission?.(PERMISSIONS.MARKETPLACE_MANAGE));
  const productIdParam = viewParams.productId ? Number(viewParams.productId) : null;
  const isEdit = Boolean(productIdParam);

  const [step, setStep] = useState(0);
  const [form, setForm] = useState(emptyForm);
  const [slugTouched, setSlugTouched] = useState(false);
  const [productId, setProductId] = useState(productIdParam);
  const [images, setImages] = useState([]);
  const [variants, setVariants] = useState([]);
  const [pendingFiles, setPendingFiles] = useState([]);
  const [categories, setCategories] = useState([]);
  const [brands, setBrands] = useState([]);
  const [loading, setLoading] = useState(Boolean(productIdParam));
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [units, setUnits] = useState(PRODUCT_UNITS);

  useEffect(() => {
    let cancelled = false;
    fetchProductUnits().then((list) => {
      if (!cancelled) setUnits(list);
    });
    return () => {
      cancelled = true;
    };
  }, []);

  // Legacy products may hold a unit outside the standard list; keep it visible until the vendor changes it.
  const unitOptions = useMemo(
    () => (form.unitOfMeasure && !units.includes(form.unitOfMeasure) ? [form.unitOfMeasure, ...units] : units),
    [units, form.unitOfMeasure]
  );

  const subcategories = useMemo(() => {
    const parent = categories.find((c) => String(c.id) === String(form.categoryId));
    return parent?.children || [];
  }, [categories, form.categoryId]);

  const discountPercent = useMemo(() => {
    const price = Number(form.price);
    const sale = Number(form.salePrice);
    if (!price || !sale || sale >= price || Number.isNaN(price) || Number.isNaN(sale)) {
      return null;
    }
    return Math.round(((price - sale) / price) * 1000) / 10;
  }, [form.price, form.salePrice]);

  useEffect(() => {
    Promise.all([fetchProductCategories(), fetchProductBrands()])
      .then(([cats, brandRows]) => {
        setCategories(cats);
        setBrands(brandRows);
      })
      .catch(() => {
        setCategories([]);
        setBrands([]);
      });
  }, []);

  useEffect(() => {
    if (!productIdParam) return;
    let cancelled = false;
    (async () => {
      setLoading(true);
      setError("");
      try {
        const product = await fetchVendorProduct(productIdParam);
        if (cancelled) return;
        setForm(productToForm(product));
        setSlugTouched(Boolean(product.slug));
        setProductId(product.id);
        setImages(product.images || []);
        setVariants(
          (product.variants || []).map((v) => ({
            id: v.id,
            name: v.name || "",
            sku: v.sku || "",
            price: v.price != null ? String(v.price) : "",
            salePrice: v.salePrice != null ? String(v.salePrice) : "",
            quantity: String(v.quantity ?? 0),
            isActive: v.isActive !== false,
            attributesJson: v.attributesJson || "",
          }))
        );
      } catch (err) {
        if (!cancelled) {
          setError(getApiErrorMessage(err, "Unable to load product."));
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [productIdParam]);

  const setField = (name, value) => {
    setForm((prev) => {
      const next = { ...prev, [name]: value };
      if (name === "name" && !slugTouched) {
        next.slug = slugify(value);
      }
      if (name === "categoryId") {
        next.subcategoryId = "";
      }
      return next;
    });
  };

  const handleChange = (e) => {
    const { name, value, type, checked } = e.target;
    setField(name, type === "checkbox" ? checked : value);
  };

  const saveDraft = async ({ alsoSubmit = false } = {}) => {
    setSaving(true);
    setError("");
    setMessage("");
    try {
      if (!form.name.trim()) {
        throw new Error("Product name is required.");
      }
      const price = Number(form.price);
      if (Number.isNaN(price) || price < 0) {
        throw new Error("Enter a valid price.");
      }

      const payload = buildPayload(form, { includeStock: !productId });
      let saved;
      if (productId) {
        saved = await updateVendorProduct(productId, payload);
      } else {
        saved = await createVendorProduct(payload);
        setProductId(saved.id);
      }

      if (pendingFiles.length > 0 && saved?.id) {
        saved = await uploadVendorProductImages(saved.id, pendingFiles);
        setPendingFiles([]);
      }

      setImages(saved.images || []);
      setVariants(
        (saved.variants || []).map((v) => ({
          id: v.id,
          name: v.name || "",
          sku: v.sku || "",
          price: v.price != null ? String(v.price) : "",
          salePrice: v.salePrice != null ? String(v.salePrice) : "",
          quantity: String(v.quantity ?? 0),
          isActive: v.isActive !== false,
          attributesJson: v.attributesJson || "",
        }))
      );

      // Persist local variant rows that were added in the wizard
      const localNew = variants.filter((v) => !v.id && v.name.trim());
      for (const row of localNew) {
        await upsertProductVariant(saved.id, {
          name: row.name.trim(),
          sku: row.sku.trim() || undefined,
          price: numOrNull(row.price),
          salePrice: numOrNull(row.salePrice),
          quantity: Number(row.quantity) || 0,
          isActive: row.isActive !== false,
          attributesJson: row.attributesJson.trim() || undefined,
        });
      }
      if (localNew.length) {
        const refreshed = await fetchVendorProduct(saved.id);
        setImages(refreshed.images || []);
        setVariants(
          (refreshed.variants || []).map((v) => ({
            id: v.id,
            name: v.name || "",
            sku: v.sku || "",
            price: v.price != null ? String(v.price) : "",
            salePrice: v.salePrice != null ? String(v.salePrice) : "",
            quantity: String(v.quantity ?? 0),
            isActive: v.isActive !== false,
            attributesJson: v.attributesJson || "",
          }))
        );
        saved = refreshed;
      }

      if (alsoSubmit) {
        saved = await submitVendorProduct(saved.id);
        setMessage("Product saved and submitted for approval.");
      } else {
        setMessage(isEdit || productId ? "Draft saved." : "Product created as draft.");
      }

      if (alsoSubmit) {
        navigateToView?.("products-detail", { productId: saved.id });
      }
      return saved;
    } catch (err) {
      setError(getApiErrorMessage(err, err?.message || "Unable to save product."));
      return null;
    } finally {
      setSaving(false);
    }
  };

  const MAX_PRODUCT_IMAGES = 8;

  const addPendingFiles = (fileList) => {
    const incoming = Array.from(fileList || []).filter((f) => f && f.type?.startsWith("image/"));
    if (incoming.length === 0) return;
    setPendingFiles((prev) => {
      const room = Math.max(0, MAX_PRODUCT_IMAGES - images.length - prev.length);
      if (room <= 0) {
        setError(`A product can have at most ${MAX_PRODUCT_IMAGES} images.`);
        return prev;
      }
      if (incoming.length > room) {
        setError(`Only ${room} more image(s) can be added (max ${MAX_PRODUCT_IMAGES}).`);
      } else {
        setError("");
      }
      return [...prev, ...incoming.slice(0, room)];
    });
    setMessage("");
  };

  const uploadPending = async (filesOverride) => {
    const batch = filesOverride ?? pendingFiles;
    if (!productId || batch.length === 0) return;
    setSaving(true);
    setError("");
    try {
      const saved = await uploadVendorProductImages(productId, batch);
      setImages(saved.images || []);
      setPendingFiles([]);
      setMessage(
        batch.length === 1 ? "Image uploaded." : `${batch.length} images uploaded.`
      );
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to upload images."));
    } finally {
      setSaving(false);
    }
  };

  const handleDeleteImage = async (imageId) => {
    if (!productId) return;
    setSaving(true);
    try {
      await deleteVendorProductImage(productId, imageId);
      setImages((prev) => prev.filter((img) => img.id !== imageId));
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to delete image."));
    } finally {
      setSaving(false);
    }
  };

  const handleFeatured = async (imageId) => {
    if (!productId) return;
    setSaving(true);
    try {
      await updateVendorProductImage(productId, imageId, { isFeatured: true });
      setImages((prev) =>
        prev.map((img) => ({ ...img, isFeatured: img.id === imageId }))
      );
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to update image."));
    } finally {
      setSaving(false);
    }
  };

  const handleAltChange = async (imageId, altText) => {
    if (!productId) return;
    try {
      await updateVendorProductImage(productId, imageId, { altText });
      setImages((prev) =>
        prev.map((img) => (img.id === imageId ? { ...img, altText } : img))
      );
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to update alt text."));
    }
  };

  const moveImage = async (index, direction) => {
    if (!productId) return;
    const next = [...images];
    const target = index + direction;
    if (target < 0 || target >= next.length) return;
    const tmp = next[index];
    next[index] = next[target];
    next[target] = tmp;
    setImages(next);
    try {
      await reorderVendorProductImages(productId, {
        imageIdsInOrder: next.map((img) => img.id),
      });
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to reorder images."));
    }
  };

  const addVariantRow = () => {
    setVariants((prev) => [
      ...prev,
      {
        id: null,
        name: "",
        sku: "",
        price: "",
        salePrice: "",
        quantity: "0",
        isActive: true,
        attributesJson: "",
      },
    ]);
  };

  const updateVariantRow = (index, patch) => {
    setVariants((prev) => prev.map((row, i) => (i === index ? { ...row, ...patch } : row)));
  };

  const removeVariantRow = async (index) => {
    const row = variants[index];
    if (row?.id && productId) {
      setSaving(true);
      try {
        await deleteProductVariant(productId, row.id);
      } catch (err) {
        setError(getApiErrorMessage(err, "Unable to delete variant."));
        setSaving(false);
        return;
      }
      setSaving(false);
    }
    setVariants((prev) => prev.filter((_, i) => i !== index));
  };

  if (!canManage) {
    return (
      <>
        <PageHeader title="Access Denied" icon="🔒" subtitle="Product management requires marketplace:manage." />
        <div className="max-w-xl rounded-xl bg-white p-8 shadow-md">
          <p className="text-slate-600">Your role cannot create or edit products.</p>
        </div>
      </>
    );
  }

  if (loading) {
    return (
      <>
        <PageHeader title={isEdit ? "Edit Product" : "New Product"} icon="✏️" />
        <div className="rounded-xl bg-white p-8 text-center text-slate-500 shadow-md">
          Loading product…
        </div>
      </>
    );
  }

  return (
    <>
      <PageHeader
        title={isEdit || productId ? "Edit Product" : "New Product"}
        icon="✏️"
        subtitle="Complete each step, then save as draft or submit for approval."
      />

      <div className="mb-6 flex flex-wrap gap-2">
        {STEPS.map((label, idx) => (
          <button
            key={label}
            type="button"
            onClick={() => setStep(idx)}
            className={`rounded-full px-3 py-1.5 text-xs font-semibold ${
              idx === step
                ? "bg-blue-600 text-white"
                : idx < step
                  ? "bg-slate-800 text-white"
                  : "bg-slate-100 text-slate-600"
            }`}
          >
            {idx + 1}. {label}
          </button>
        ))}
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}
      {message && <p className="mb-3 text-sm text-emerald-700">{message}</p>}

      <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
        {step === 0 && (
          <div className="grid gap-4 md:grid-cols-2">
            <label className={labelClass}>
              Name *
              <input name="name" value={form.name} onChange={handleChange} className={inputClass} />
            </label>
            <label className={labelClass}>
              Slug
              <input
                name="slug"
                value={form.slug}
                onChange={(e) => {
                  setSlugTouched(true);
                  handleChange(e);
                }}
                className={inputClass}
              />
            </label>
            <label className={`${labelClass} md:col-span-2`}>
              Short description
              <input
                name="shortDescription"
                value={form.shortDescription}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={`${labelClass} md:col-span-2`}>
              Description
              <textarea
                name="description"
                rows={4}
                value={form.description}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Category
              <select
                name="categoryId"
                value={form.categoryId}
                onChange={handleChange}
                className={inputClass}
              >
                <option value="">Select category</option>
                {categories.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </select>
            </label>
            <label className={labelClass}>
              Subcategory
              <select
                name="subcategoryId"
                value={form.subcategoryId}
                onChange={handleChange}
                disabled={!form.categoryId}
                className={inputClass}
              >
                <option value="">Select subcategory</option>
                {subcategories.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </select>
            </label>
            <label className={labelClass}>
              Brand
              <select name="brandId" value={form.brandId} onChange={handleChange} className={inputClass}>
                <option value="">Select brand</option>
                {brands.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.name}
                  </option>
                ))}
              </select>
            </label>
            <label className={labelClass}>
              Product type
              <select
                name="productType"
                value={form.productType}
                onChange={handleChange}
                className={inputClass}
              >
                <option value="Simple">Simple</option>
                <option value="Variable">Variable</option>
              </select>
            </label>
            <label className={labelClass}>
              SKU
              <input name="sku" value={form.sku} onChange={handleChange} className={inputClass} />
            </label>
            <label className={labelClass}>
              Barcode
              <input
                name="barcode"
                value={form.barcode}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Tags
              <input name="tags" value={form.tags} onChange={handleChange} className={inputClass} />
            </label>
            <label className={labelClass}>
              Search keywords
              <input
                name="searchKeywords"
                value={form.searchKeywords}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
          </div>
        )}

        {step === 1 && (
          <div className="space-y-4">
            {!productId && (
              <p className="rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-800">
                Save a draft first to upload images, or select multiple files below — they upload after create.
              </p>
            )}
            <label className={labelClass}>
              Upload images (select multiple)
              <input
                type="file"
                accept="image/jpeg,image/png,image/webp,image/jpg,.jpg,.jpeg,.png,.webp"
                multiple
                onChange={(e) => {
                  addPendingFiles(e.target.files);
                  e.target.value = "";
                }}
                className="mt-1 block w-full text-sm"
              />
              <span className="mt-1 block text-xs text-slate-500">
                Hold Ctrl/Cmd (or Shift) to pick several JPG, PNG, or WebP files at once.
                Up to {MAX_PRODUCT_IMAGES} images per product ({images.length} saved
                {pendingFiles.length ? `, ${pendingFiles.length} pending` : ""}).
              </span>
            </label>
            {pendingFiles.length > 0 && (
              <div className="space-y-3 rounded-xl border border-slate-200 bg-slate-50 p-3">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <p className="text-sm font-medium text-slate-700">
                    {pendingFiles.length} file(s) ready to upload
                  </p>
                  <div className="flex flex-wrap gap-2">
                    {productId && (
                      <button
                        type="button"
                        disabled={saving}
                        onClick={() => uploadPending()}
                        className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500 disabled:opacity-50"
                      >
                        {saving ? "Uploading…" : `Upload ${pendingFiles.length} now`}
                      </button>
                    )}
                    <button
                      type="button"
                      disabled={saving}
                      onClick={() => setPendingFiles([])}
                      className="rounded-xl border border-slate-300 px-3 py-2 text-sm text-slate-700 hover:bg-white"
                    >
                      Clear selection
                    </button>
                  </div>
                </div>
                <ul className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
                  {pendingFiles.map((file, index) => (
                    <li
                      key={`${file.name}-${file.size}-${index}`}
                      className="flex items-center gap-2 rounded-lg border border-slate-200 bg-white p-2"
                    >
                      <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded bg-slate-100 text-[10px] font-semibold uppercase text-slate-500">
                        {file.name.split(".").pop() || "img"}
                      </div>
                      <div className="min-w-0 flex-1">
                        <p className="truncate text-xs font-medium text-slate-800">{file.name}</p>
                        <p className="text-[10px] text-slate-500">
                          {(file.size / 1024).toFixed(0)} KB
                        </p>
                      </div>
                      <button
                        type="button"
                        className="text-xs font-semibold text-red-600 hover:underline"
                        onClick={() =>
                          setPendingFiles((prev) => prev.filter((_, i) => i !== index))
                        }
                      >
                        Remove
                      </button>
                    </li>
                  ))}
                </ul>
              </div>
            )}
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
              {images.map((img, index) => {
                const src = resolveMediaUrl(img.imageUrl);
                return (
                  <div
                    key={img.id}
                    className="rounded-xl border border-slate-200 p-3"
                  >
                    {src ? (
                      <img src={src} alt={img.altText || ""} className="mb-2 h-32 w-full rounded-lg object-cover" />
                    ) : (
                      <div className="mb-2 flex h-32 items-center justify-center rounded-lg bg-slate-100 text-sm text-slate-400">
                        No preview
                      </div>
                    )}
                    <input
                      type="text"
                      defaultValue={img.altText}
                      placeholder="Alt text"
                      onBlur={(e) => handleAltChange(img.id, e.target.value)}
                      className={inputClass}
                    />
                    <div className="mt-2 flex flex-wrap gap-1">
                      <button
                        type="button"
                        onClick={() => handleFeatured(img.id)}
                        className={`rounded-lg px-2 py-1 text-[11px] font-medium ${
                          img.isFeatured
                            ? "bg-blue-600 text-white"
                            : "border border-slate-200 text-slate-700"
                        }`}
                      >
                        Featured
                      </button>
                      <button
                        type="button"
                        onClick={() => moveImage(index, -1)}
                        className="rounded-lg border border-slate-200 px-2 py-1 text-[11px]"
                      >
                        ↑
                      </button>
                      <button
                        type="button"
                        onClick={() => moveImage(index, 1)}
                        className="rounded-lg border border-slate-200 px-2 py-1 text-[11px]"
                      >
                        ↓
                      </button>
                      <button
                        type="button"
                        onClick={() => handleDeleteImage(img.id)}
                        className="rounded-lg border border-red-200 px-2 py-1 text-[11px] text-red-700"
                      >
                        Delete
                      </button>
                    </div>
                  </div>
                );
              })}
            </div>
          </div>
        )}

        {step === 2 && (
          <div className="grid gap-4 md:grid-cols-2">
            <label className={labelClass}>
              Retail price *
              <input
                name="price"
                type="number"
                min="0"
                step="0.01"
                value={form.price}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Sale price
              <input
                name="salePrice"
                type="number"
                min="0"
                step="0.01"
                value={form.salePrice}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            {discountPercent != null && (
              <p className="md:col-span-2 text-sm font-medium text-emerald-700">
                Sale discount: {discountPercent}%
              </p>
            )}
            <label className={labelClass}>
              Cost price (private)
              <input
                name="costPrice"
                type="number"
                min="0"
                step="0.01"
                value={form.costPrice}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Wholesale price
              <input
                name="wholesalePrice"
                type="number"
                min="0"
                step="0.01"
                value={form.wholesalePrice}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Currency
              <input
                name="currency"
                value={form.currency}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Tax rate (%)
              <input
                name="taxRate"
                type="number"
                min="0"
                step="0.01"
                value={form.taxRate}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Sale start
              <input
                name="saleStartAt"
                type="datetime-local"
                value={form.saleStartAt}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Sale end
              <input
                name="saleEndAt"
                type="datetime-local"
                value={form.saleEndAt}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
          </div>
        )}

        {step === 3 && (
          <div className="grid gap-4 md:grid-cols-2">
            {!productId && (
              <>
                <label className={labelClass}>
                  Initial quantity
                  <input
                    name="initialQuantity"
                    type="number"
                    min="0"
                    value={form.initialQuantity}
                    onChange={handleChange}
                    className={inputClass}
                  />
                </label>
                <label className={labelClass}>
                  Current quantity
                  <input
                    name="currentQuantity"
                    type="number"
                    min="0"
                    value={form.currentQuantity}
                    onChange={handleChange}
                    className={inputClass}
                  />
                </label>
              </>
            )}
            {productId && (
              <p className="md:col-span-2 text-sm text-slate-600">
                Stock adjustments after create are done from the Inventory console or product detail.
              </p>
            )}
            <label className={labelClass}>
              Low-stock threshold
              <input
                name="stockThreshold"
                type="number"
                min="1"
                value={form.stockThreshold}
                onChange={handleChange}
                className={inputClass}
              />
              <span className="mt-1 block text-xs font-normal text-slate-500">
                Fixed platform default is 10 units. Products at or below this show Low Stock
                and trigger one restock email per low-stock cycle.
              </span>
            </label>
            <label className={labelClass}>
              Unit of measure
              <select
                name="unitOfMeasure"
                value={form.unitOfMeasure}
                onChange={handleChange}
                className={inputClass}
              >
                <option value="">Select a unit…</option>
                {unitOptions.map((unit) => (
                  <option key={unit} value={unit}>
                    {unit}
                  </option>
                ))}
              </select>
            </label>
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="checkbox"
                name="manageStock"
                checked={form.manageStock}
                onChange={handleChange}
              />
              Manage stock
            </label>
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="checkbox"
                name="allowBackorders"
                checked={form.allowBackorders}
                onChange={handleChange}
              />
              Allow backorders
            </label>
            <label className="flex items-start gap-2 text-sm text-slate-700 md:col-span-2">
              <input
                type="checkbox"
                name="isBestSeller"
                checked={form.isBestSeller}
                onChange={handleChange}
                className="mt-1"
              />
              <span>
                <span className="font-medium">Mark as Best Seller</span>
                <span className="mt-0.5 block text-xs text-slate-500">
                  Promotes this product in marketplace search and category listings and shows a
                  Best Seller badge on product cards. Only you (or an admin) can change this.
                </span>
              </span>
            </label>
          </div>
        )}

        {step === 4 && (
          <div className="grid gap-4 md:grid-cols-2">
            <label className={labelClass}>
              Weight
              <input
                name="weight"
                type="number"
                min="0"
                step="0.01"
                value={form.weight}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Weight unit
              <input
                name="weightUnit"
                value={form.weightUnit}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Length
              <input
                name="length"
                type="number"
                min="0"
                step="0.01"
                value={form.length}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Width
              <input
                name="width"
                type="number"
                min="0"
                step="0.01"
                value={form.width}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Height
              <input
                name="height"
                type="number"
                min="0"
                step="0.01"
                value={form.height}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Dimension unit
              <input
                name="dimensionUnit"
                value={form.dimensionUnit}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Shipping class
              <input
                name="shippingClass"
                value={form.shippingClass}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Processing time (days)
              <input
                name="processingTimeDays"
                type="number"
                min="0"
                value={form.processingTimeDays}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="checkbox"
                name="shippingRequired"
                checked={form.shippingRequired}
                onChange={handleChange}
              />
              Shipping required
            </label>
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="checkbox"
                name="freeShipping"
                checked={form.freeShipping}
                onChange={handleChange}
              />
              Free shipping
            </label>
          </div>
        )}

        {step === 5 && (
          <div className="grid gap-4 md:grid-cols-2">
            <label className={labelClass}>
              SEO title
              <input
                name="seoTitle"
                value={form.seoTitle}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={labelClass}>
              Canonical URL
              <input
                name="canonicalUrl"
                value={form.canonicalUrl}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={`${labelClass} md:col-span-2`}>
              SEO description
              <textarea
                name="seoDescription"
                rows={3}
                value={form.seoDescription}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={`${labelClass} md:col-span-2`}>
              SEO keywords
              <input
                name="seoKeywords"
                value={form.seoKeywords}
                onChange={handleChange}
                className={inputClass}
              />
            </label>
            <label className={`${labelClass} md:col-span-2`}>
              Specifications (JSON)
              <textarea
                name="specificationsJson"
                rows={6}
                value={form.specificationsJson}
                onChange={handleChange}
                placeholder='{"material":"cotton","color":"navy"}'
                className={`${inputClass} font-mono text-xs`}
              />
            </label>
          </div>
        )}

        {step === 6 && (
          <div className="space-y-4">
            <div className="flex items-center justify-between">
              <p className="text-sm text-slate-600">Add variant rows (saved with draft).</p>
              <button
                type="button"
                onClick={addVariantRow}
                className="rounded-xl bg-slate-900 px-3 py-1.5 text-sm font-medium text-white"
              >
                Add variant
              </button>
            </div>
            {variants.length === 0 && (
              <p className="text-sm text-slate-500">No variants yet.</p>
            )}
            {variants.map((row, index) => (
              <div
                key={row.id || `new-${index}`}
                className="grid gap-3 rounded-xl border border-slate-200 p-3 md:grid-cols-3"
              >
                <label className={labelClass}>
                  Name
                  <input
                    value={row.name}
                    onChange={(e) => updateVariantRow(index, { name: e.target.value })}
                    className={inputClass}
                  />
                </label>
                <label className={labelClass}>
                  SKU
                  <input
                    value={row.sku}
                    onChange={(e) => updateVariantRow(index, { sku: e.target.value })}
                    className={inputClass}
                  />
                </label>
                <label className={labelClass}>
                  Qty
                  <input
                    type="number"
                    value={row.quantity}
                    onChange={(e) => updateVariantRow(index, { quantity: e.target.value })}
                    className={inputClass}
                  />
                </label>
                <label className={labelClass}>
                  Price
                  <input
                    type="number"
                    value={row.price}
                    onChange={(e) => updateVariantRow(index, { price: e.target.value })}
                    className={inputClass}
                  />
                </label>
                <label className={labelClass}>
                  Sale price
                  <input
                    type="number"
                    value={row.salePrice}
                    onChange={(e) => updateVariantRow(index, { salePrice: e.target.value })}
                    className={inputClass}
                  />
                </label>
                <div className="flex items-end gap-2">
                  <label className="flex items-center gap-2 text-sm text-slate-700">
                    <input
                      type="checkbox"
                      checked={row.isActive}
                      onChange={(e) => updateVariantRow(index, { isActive: e.target.checked })}
                    />
                    Active
                  </label>
                  <button
                    type="button"
                    onClick={() => removeVariantRow(index)}
                    className="rounded-lg border border-red-200 px-3 py-2 text-xs font-medium text-red-700"
                  >
                    Remove
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}

        {step === 7 && (
          <div className="space-y-3 text-sm text-slate-700">
            <h3 className="text-base font-semibold text-slate-900">Review</h3>
            <p>
              <span className="font-medium">Name:</span> {form.name || "—"}
            </p>
            <p>
              <span className="font-medium">Slug:</span> {form.slug || "—"}
            </p>
            <p>
              <span className="font-medium">Price:</span> {form.currency} {form.price || "0"}
              {form.salePrice ? ` · Sale ${form.salePrice}` : ""}
              {discountPercent != null ? ` (${discountPercent}% off)` : ""}
            </p>
            <p>
              <span className="font-medium">SKU:</span> {form.sku || "—"}
            </p>
            <p>
              <span className="font-medium">Images:</span> {images.length}
              {pendingFiles.length ? ` (+${pendingFiles.length} pending)` : ""}
            </p>
            <p>
              <span className="font-medium">Variants:</span> {variants.length}
            </p>
            <div className="flex flex-wrap gap-2 pt-4">
              <button
                type="button"
                disabled={saving}
                onClick={() => saveDraft({ alsoSubmit: false })}
                className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50 disabled:opacity-50"
              >
                {saving ? "Saving…" : "Save draft"}
              </button>
              <button
                type="button"
                disabled={saving}
                onClick={() => saveDraft({ alsoSubmit: true })}
                className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-500 disabled:opacity-50"
              >
                {saving ? "Submitting…" : "Submit for approval"}
              </button>
              {productId && (
                <button
                  type="button"
                  onClick={() => navigateToView?.("products-detail", { productId })}
                  className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700"
                >
                  View product
                </button>
              )}
            </div>
          </div>
        )}

        <div className="mt-6 flex flex-wrap justify-between gap-2 border-t border-slate-100 pt-4">
          <button
            type="button"
            disabled={step === 0}
            onClick={() => setStep((s) => Math.max(0, s - 1))}
            className="rounded-xl border border-slate-300 px-4 py-2 text-sm disabled:opacity-40"
          >
            Back
          </button>
          <div className="flex gap-2">
            <button
              type="button"
              onClick={() => onNavigate?.("/products/manage")}
              className="rounded-xl border border-slate-300 px-4 py-2 text-sm text-slate-700"
            >
              Cancel
            </button>
            {step < STEPS.length - 1 && (
              <button
                type="button"
                onClick={() => setStep((s) => Math.min(STEPS.length - 1, s + 1))}
                className="rounded-xl bg-slate-900 px-4 py-2 text-sm font-semibold text-white"
              >
                Next
              </button>
            )}
          </div>
        </div>
      </div>
    </>
  );
}
