const BASE_URL = "/api/Vessel";

const LocationService = {
  // Fetch all custom saved locations for a vessel
  async getByVessel(vesselId: number | string, token?: string): Promise<string[]> {
    try {
      const res = await fetch(`${BASE_URL}/${vesselId}/locations`, {
        headers: token ? { Authorization: `Bearer ${token}` } : {},
      });
      if (!res.ok) return [];
      return res.json();
    } catch {
      return [];
    }
  },

  // Save a new custom location name to a vessel
  async save(vesselId: number | string, locationName: string, token?: string): Promise<void> {
    await fetch(`${BASE_URL}/${vesselId}/locations`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
      body: JSON.stringify(locationName),
    });
  },
  // Delete a custom location from a vessel
  async delete(vesselId: number | string, locationName: string, token?: string): Promise<void> {
    await fetch(`${BASE_URL}/${vesselId}/locations/${encodeURIComponent(locationName)}`, {
      method: "DELETE",
      headers: {
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
    });
  },
};

export default LocationService;
