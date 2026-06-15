const API_URL = "/api/Component";

// Builds headers for any request that needs auth and/or company context
function authHeaders(token?: string | null, companyId?: number | null, json = false): Record<string, string> {
  const headers: Record<string, string> = {};
  if (json)      headers["Content-Type"] = "application/json";
  if (token)     headers["Authorization"] = `Bearer ${token}`;
  if (companyId) headers["X-Company-Id"]  = String(companyId);
  return headers;
}

async function parseErrorResponse(response: Response, defaultMessage: string) {
  const text = await response.text();
  const trimmed = text?.trim();
  if (!trimmed) return defaultMessage;

  try {
    const json = JSON.parse(trimmed);
    return json?.message || json?.Message || json?.error || json?.detail || defaultMessage;
  } catch {
    if (trimmed.startsWith("<")) return defaultMessage;
    return trimmed;
  }
}

export const ComponentService = {
  getById: async (id: string | number, token?: string | null) => {
    const response = await fetch(`${API_URL}/GetById/${id}`, {
      headers: authHeaders(token),
    });
    if (!response.ok) throw new Error("Failed to fetch component");
    return await response.json();
  },
  getByVesselId: async (vesselId: number, token?: string | null) => {
    const response = await fetch(`${API_URL}/GetByVesselId/${vesselId}`, {
      headers: authHeaders(token),
    });
    if (!response.ok) throw new Error("Failed to fetch components");
    return await response.json();
  },
  getByImo: async (imoNo: string, token?: string | null, startDate?: string, endDate?: string,
         location?: string, type?: string, hazmat?: string) => {
    const queryParams = new URLSearchParams();
    if (startDate) queryParams.append("startDate", startDate);
    if (endDate)   queryParams.append("endDate", endDate);
    if (location)  queryParams.append("location", location);
    if (type)      queryParams.append("type", type);
    if (hazmat)    queryParams.append("hazmat", hazmat);
    const queryString = queryParams.toString() ? `?${queryParams.toString()}` : "";
    const response = await fetch(`${API_URL}/GetByImo/${imoNo}${queryString}`, {
      headers: authHeaders(token),
    });
    if (!response.ok) throw new Error("Failed to fetch components");
    return await response.json();
  },
  create: async (payload: unknown, token?: string | null, companyId?: number | null) => {
    const response = await fetch(`${API_URL}/create`, {
      method: "POST",
      headers: authHeaders(token, companyId, true),
      body: JSON.stringify(payload),
    });
    if (!response.ok) throw new Error("Failed to create component");
    return await response.json();
  },
  update: async (id: string | number, payload: unknown, token?: string | null, companyId?: number | null) => {
    const response = await fetch(`${API_URL}/update/${id}`, {
      method: "PUT",
      headers: authHeaders(token, companyId, true),
      body: JSON.stringify(payload),
    });
    if (!response.ok) throw new Error("Failed to update component");
    return response.json();
  },
  softDelete: async (id: number, token?: string | null, companyId?: number | null) => {
    const response = await fetch(`${API_URL}/soft-delete/${id}`, {
      method: "PUT",
      headers: authHeaders(token, companyId),
    });
    if (!response.ok) throw new Error("Failed to mark component as removed");
    return response.json();
  },
  restore: async (id: number, token?: string | null, companyId?: number | null) => {
    const response = await fetch(`${API_URL}/restore/${id}`, {
      method: "PUT",
      headers: authHeaders(token, companyId),
    });
    if (!response.ok) throw new Error("Failed to restore component");
    return response.json();
  },
  deleteById: async (id: number, token?: string | null, companyId?: number | null) => {
    const response = await fetch(`${API_URL}/delete/${id}`, {
      method: "DELETE",
      headers: authHeaders(token, companyId),
    });
    if (!response.ok) throw new Error("Failed to delete component");
  },
  exportExcel: async (imoNo: string, token?: string | null): Promise<Blob> => {
    const response = await fetch(`${API_URL}/export/${imoNo}`, {
      headers: authHeaders(token),
    });
    if (!response.ok) {
      const message = await parseErrorResponse(response, `Excel export failed (${response.status})`);
      throw new Error(message);
    }
    return response.blob();
  },
  exportPdf: async (imoNo: string, token?: string | null): Promise<Blob> => {
    const response = await fetch(`${API_URL}/export-pdf/${imoNo}`, {
      headers: authHeaders(token),
    });
    if (!response.ok) {
      const message = await parseErrorResponse(response, `PDF export failed (${response.status})`);
      throw new Error(message);
    }
    return response.blob();
  },
  importExcel: async (imoNo: string, file: File, token?: string | null, companyId?: number | null): Promise<void> => {
    const formData = new FormData();
    formData.append("file", file);
    const response = await fetch(`${API_URL}/import/${imoNo}`, {
      method: "POST",
      headers: authHeaders(token, companyId),
      body: formData,
    });
    if (!response.ok) {
      const errorText = await response.text();
      throw new Error(errorText || "Import failed");
    }
  },
};
