import type { Vessel } from "../models/Vessel";

// Shape returned by the global (Wikidata) vessel search
export interface VesselSearchResult {
    name: string;
    imoNo: string;
}

const API_URL = "/api/Vessel";

export const VesselService = {
  getAll: async (token: string, companyId: number): Promise<Vessel[]> => {
    const response = await fetch(`${API_URL}/GetAll?companyId=${companyId}`, {
      headers: {
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      }
    });
    if (!response.ok) throw new Error("Failed to fetch fleet");
    return await response.json();
  },

  searchGlobal: async (query: string, token: string): Promise<VesselSearchResult[]> => {
    const response = await fetch(`${API_URL}/SearchGlobal?query=${encodeURIComponent(query)}`, {
        headers: {
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      }
    });
    if (!response.ok) throw new Error("Failed to search vessels");
    return await response.json();
  },

  // The caller attaches companyId to the search result before posting
  addVessel: async (vessel: VesselSearchResult, token: string): Promise<any> => {
    const response = await fetch(`${API_URL}/AddFromGlobal`, {
        method: 'POST',
        headers: { 
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${token}` 
        },
        body: JSON.stringify(vessel)
    });
    if (!response.ok) {
        const msg = await response.text();
        throw new Error(msg || "Failed to add vessel");
    }
    return response.ok;
  }
};