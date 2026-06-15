import React, { createContext, useContext, useState, useEffect, useCallback } from "react";
import { useAuth } from "react-oidc-context";

export type CompanyRole = "Spectator" | "Manager" | "Admin";

interface Company {
  id: number;
  name: string;
  role: CompanyRole;
}

interface CompanyContextType {
  selectedCompanyId: number | null;
  setSelectedCompanyId: (id: number | null) => void;
  isAdmin: boolean;
  availableCompanies: Company[];
  addCompany: (name: string) => void;
  deleteCompany: (id: number) => Promise<void>;
  isLoading: boolean;
  refreshCompanies: () => Promise<void>;
  /** True when the current user has Manager or Admin role in the selected company */
  canWrite: boolean;
  /** The current user's role string in the selected company, or null if none selected */
  companyRole: CompanyRole | null;
}

const CompanyContext = createContext<CompanyContextType | undefined>(undefined);

export const CompanyProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const auth = useAuth();
  const [selectedCompanyId, setSelectedCompanyId] = useState<number | null>(null);
  const [availableCompanies, setAvailableCompanies] = useState<Company[]>([]);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isAdmin, setIsAdmin] = useState<boolean>(false);

  const fetchMyCompanies = useCallback(async () => {
    if (!auth.isAuthenticated || !auth.user?.access_token) {
      setIsLoading(false);
      setIsAdmin(false);
      return;
    }

    try {
      setIsLoading(true);

      const headers = {
        'Authorization': `Bearer ${auth.user.access_token}`,
        'Content-Type': 'application/json'
      };

      // Check admin status from DB and fetch companies concurrently
      const [adminRes, companyRes] = await Promise.all([
        fetch('/api/AdminUser/check-admin', { headers }),
        fetch('/api/Company/GetAll', { headers })
      ]);

      if (adminRes.ok) {
        const adminData = await adminRes.json();
        setIsAdmin(adminData.isAdmin);
      }

      if (!companyRes.ok) throw new Error("Failed to fetch companies from database");

      // API returns [{ id, name, role }] — role is "Spectator" | "Manager" | "Admin"
      const realCompanies: Company[] = await companyRes.json();
      setAvailableCompanies(realCompanies);

      if (realCompanies.length > 0) {
        setSelectedCompanyId((currentId) => {
          if (currentId === null || !realCompanies.some(c => c.id === currentId)) {
            return realCompanies[0].id;
          }
          return currentId;
        });
      } else {
        setSelectedCompanyId(null);
      }

    } catch (error) {
      console.error("Error loading context data:", error);
    } finally {
      setIsLoading(false);
    }
  }, [auth.isAuthenticated, auth.user?.access_token]);

  useEffect(() => {
    fetchMyCompanies();
  }, [fetchMyCompanies]);

  const addCompany = async (name: string) => {
    if (!auth.isAuthenticated || !auth.user?.access_token) return;

    try {
      const response = await fetch('/api/Company/create', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${auth.user.access_token}`
        },
        body: JSON.stringify({ name })
      });

      if (!response.ok) throw new Error(`Failed to create company`);

      const newCompany = await response.json();
      // Re-fetch to get correct role from server
      await fetchMyCompanies();
      setSelectedCompanyId(newCompany.id);

    } catch (error) {
      console.error("Error creating company:", error);
    }
  };

  const deleteCompany = async (id: number) => {
    if (!auth.isAuthenticated || !auth.user?.access_token) return;

    try {
      const response = await fetch(`/api/Company/delete/${id}`, {
        method: 'DELETE',
        headers: { 'Authorization': `Bearer ${auth.user.access_token}` }
      });

      if (!response.ok) throw new Error(`Failed to delete company`);

      setAvailableCompanies((prev) => {
        const updated = prev.filter(c => c.id !== id);
        if (selectedCompanyId === id) {
          setSelectedCompanyId(updated.length > 0 ? updated[0].id : null);
        }
        return updated;
      });

    } catch (error) {
      console.error("Error deleting company:", error);
      throw error;
    }
  };

  // Derive write permission and current role from selected company
  const selectedCompany = availableCompanies.find(c => c.id === selectedCompanyId) ?? null;
  const companyRole: CompanyRole | null = selectedCompany?.role ?? null;
  const canWrite: boolean = companyRole === "Manager" || companyRole === "Admin";

  return (
    <CompanyContext.Provider value={{
      selectedCompanyId,
      setSelectedCompanyId,
      isAdmin,
      availableCompanies,
      addCompany,
      deleteCompany,
      isLoading,
      refreshCompanies: fetchMyCompanies,
      canWrite,
      companyRole,
    }}>
      {children}
    </CompanyContext.Provider>
  );
};

export const useCompany = () => {
  const context = useContext(CompanyContext);
  if (!context) throw new Error("useCompany must be used within a CompanyProvider");
  return context;
};
