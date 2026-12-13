import { createContext, useContext } from "react";

const DashboardNavigationContext = createContext(null);

export function DashboardNavigationProvider({ value, children }) {
  return (
    <DashboardNavigationContext.Provider value={value}>
      {children}
    </DashboardNavigationContext.Provider>
  );
}

export function useDashboardNavigationContext() {
  const context = useContext(DashboardNavigationContext);
  if (!context) {
    throw new Error("useDashboardNavigationContext must be used within DashboardNavigationProvider");
  }
  return context;
}
