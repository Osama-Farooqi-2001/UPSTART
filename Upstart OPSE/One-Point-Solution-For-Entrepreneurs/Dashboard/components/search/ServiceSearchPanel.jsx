import React, { useState, useEffect, useRef } from "react";

import { searchServices, searchAutocomplete, fetchSearchFilters } from "../../../src/api/searchApi";

import ServiceProviderCard from "./ServiceProviderCard";



const TYPE_OPTIONS = [

  { value: "", label: "All types" },

  { value: "vendor", label: "Vendors" },

  { value: "mentor", label: "Mentors" },

  { value: "marketing", label: "Marketing" },

  { value: "courier", label: "Couriers" },

];



export default function ServiceSearchPanel({

  defaultType = "",

  title,

  onOpenProfile,

  categories = [],

}) {

  const [query, setQuery] = useState("");

  const [type, setType] = useState(defaultType);

  const [category, setCategory] = useState("");

  const [results, setResults] = useState([]);

  const [suggestions, setSuggestions] = useState([]);

  const [filterCategories, setFilterCategories] = useState(categories);

  const [loading, setLoading] = useState(false);

  const [showSuggestions, setShowSuggestions] = useState(false);

  const debounceRef = useRef(null);



  const activeType = type || defaultType;



  useEffect(() => {

    fetchSearchFilters(activeType)

      .then((filters) => {

        const fromApi = filters?.categories ?? [];

        setFilterCategories(fromApi.length > 0 ? fromApi : categories);

      })

      .catch(() => setFilterCategories(categories));

  }, [activeType, categories]);



  const runSearch = async (searchQuery = query) => {

    setLoading(true);

    try {

      const data = await searchServices({

        query: searchQuery,

        type: activeType,

        category,

      });

      setResults(data);

    } catch {

      setResults([]);

    } finally {

      setLoading(false);

    }

  };



  useEffect(() => {

    runSearch("");

  }, [type, category, defaultType]);



  useEffect(() => {

    if (debounceRef.current)
    {
      clearTimeout(debounceRef.current);
    }

    if (!query.trim() || query.trim().length < 2) {

      setSuggestions([]);

      return;

    }

    debounceRef.current = setTimeout(async () => {

      try {

        const data = await searchAutocomplete(query, activeType, category);

        setSuggestions(data.slice(0, 8));

      } catch {

        setSuggestions([]);

      }

    }, 300);

    return () => clearTimeout(debounceRef.current);

  }, [query, activeType, category]);



  const handleSubmit = (e) => {

    e.preventDefault();

    setShowSuggestions(false);

    runSearch();

  };



  const pickSuggestion = (item) => {

    const label = item.label ?? item.displayName ?? "";

    setQuery(label);

    setShowSuggestions(false);

    if (item.userId && onOpenProfile) {

      onOpenProfile({ userId: item.userId, id: item.userId, ...item });

      return;

    }

    runSearch(label);

  };



  const categoryOptions =

    filterCategories.length > 0

      ? filterCategories

      : ["Technology", "Retail", "Logistics", "Branding", "Finance", "Healthcare"];



  return (

    <div className="space-y-6">

      <form onSubmit={handleSubmit} className="bg-white rounded-2xl border border-slate-200 shadow-sm p-5">

        <div className="grid gap-4 md:grid-cols-4">

          <div className="md:col-span-2 relative">

            <label className="block text-xs font-semibold uppercase text-slate-500 mb-1.5">Search</label>

            <input

              type="text"

              value={query}

              onChange={(e) => {

                setQuery(e.target.value);

                setShowSuggestions(true);

              }}

              onFocus={() => setShowSuggestions(true)}

              placeholder="Name, domain, or category..."

              className="w-full px-4 py-2.5 rounded-xl border border-slate-300 focus:outline-none focus:ring-2 focus:ring-blue-500"

            />

            {showSuggestions && suggestions.length > 0 && (

              <ul className="absolute z-20 mt-1 w-full bg-white border border-slate-200 rounded-xl shadow-lg overflow-hidden">

                {suggestions.map((item, idx) => (

                  <li key={item.userId ?? item.id ?? idx}>

                    <button

                      type="button"

                      onClick={() => pickSuggestion(item)}

                      className="w-full text-left px-4 py-2.5 hover:bg-blue-50 text-sm"

                    >

                      <span className="font-medium text-slate-900">

                        {item.label ?? item.displayName}

                      </span>

                      {item.category && (

                        <span className="ml-2 text-xs text-slate-500">{item.category}</span>

                      )}

                    </button>

                  </li>

                ))}

              </ul>

            )}

          </div>

          {!defaultType && (

            <div>

              <label className="block text-xs font-semibold uppercase text-slate-500 mb-1.5">Type</label>

              <select

                value={type}

                onChange={(e) => setType(e.target.value)}

                className="w-full px-4 py-2.5 rounded-xl border border-slate-300 focus:outline-none focus:ring-2 focus:ring-blue-500"

              >

                {TYPE_OPTIONS.map((opt) => (

                  <option key={opt.value} value={opt.value}>

                    {opt.label}

                  </option>

                ))}

              </select>

            </div>

          )}

          <div>

            <label className="block text-xs font-semibold uppercase text-slate-500 mb-1.5">Category</label>

            <select

              value={category}

              onChange={(e) => setCategory(e.target.value)}

              className="w-full px-4 py-2.5 rounded-xl border border-slate-300 focus:outline-none focus:ring-2 focus:ring-blue-500"

            >

              <option value="">All categories</option>

              {categoryOptions.map((cat) => (

                <option key={cat} value={cat}>

                  {cat}

                </option>

              ))}

            </select>

          </div>

        </div>

        <button

          type="submit"

          className="mt-4 px-5 py-2.5 bg-blue-600 text-white rounded-xl text-sm font-semibold hover:bg-blue-500 transition"

        >

          Search {title ?? "Providers"}

        </button>

      </form>



      {loading ? (

        <div className="text-center py-12 text-slate-500">Searching...</div>

      ) : results.length === 0 ? (

        <div className="text-center py-12 bg-white rounded-2xl border border-dashed border-slate-300 text-slate-500">

          No providers found. Try another keyword or filter.

        </div>

      ) : (

        <div className="grid gap-6 sm:grid-cols-2 xl:grid-cols-3">

          {results.map((provider) => (

            <ServiceProviderCard

              key={provider.id ?? provider.userId}

              provider={provider}

              onOpen={onOpenProfile}

            />

          ))}

        </div>

      )}

    </div>

  );

}


