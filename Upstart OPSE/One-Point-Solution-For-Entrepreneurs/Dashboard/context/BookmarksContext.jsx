import React, { createContext, useContext } from "react";
import { useBookmarks } from "../hooks/useBookmarks";

const BookmarksContext = createContext(null);

export function BookmarksProvider({ children }) {
  const value = useBookmarks();
  return (
    <BookmarksContext.Provider value={value}>{children}</BookmarksContext.Provider>
  );
}

export function useBookmarksContext() {
  const ctx = useContext(BookmarksContext);
  if (!ctx)
  {
    throw new Error("useBookmarksContext must be used within BookmarksProvider");
  }
  return ctx;
}
