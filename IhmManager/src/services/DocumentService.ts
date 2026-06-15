import type { ExistingFile } from "../models/Component";

const API_URL = "/api/Documents";

export const DocumentService = {
  getByComponent: async (componentId: string | number, token?: string | null) => {
    const headers: Record<string, string> = {};
    if (token) headers["Authorization"] = `Bearer ${token}`;
    const response = await fetch(`${API_URL}/get-by-component/${componentId}`, { headers });
    if (!response.ok) throw new Error("Failed to fetch documents");
    return await response.json();
  },
  sync: async (
    componentId: number,
    files: { sdoc: ExistingFile[]; md: ExistingFile[]; other: ExistingFile[] },
    deletedIds: number[] = [],
    token?: string | null
  ) => {
    const headers: Record<string, string> = {};
    if (token) headers["Authorization"] = `Bearer ${token}`;
    const formData = new FormData();
    formData.append("componentId", componentId.toString());
    formData.append("deletedIds", JSON.stringify(deletedIds));
    files.sdoc.filter(f => f.file).forEach(f => formData.append("sdocFiles", f.file!));
    files.md.filter(f => f.file).forEach(f => formData.append("mdFiles", f.file!));
    files.other.filter(f => f.file).forEach(f => formData.append("otherFiles", f.file!));
    const response = await fetch(`${API_URL}/sync`, {
      method: "POST",
      headers,
      body: formData,
    });
    if (!response.ok) throw new Error(await response.text());
    return await response.json();
  },
  getViewUrl: async (id: number, token?: string | null): Promise<string> => {
    const headers: Record<string, string> = {};
    if (token) headers["Authorization"] = `Bearer ${token}`;
    const response = await fetch(`${API_URL}/view/${id}`, { headers });
    if (!response.ok) throw new Error("Failed to get document URL");
    const data = await response.json();
    return data.url;
  },

  download: async (id: number, fileName: string, token?: string | null) => {
    const headers: Record<string, string> = {};
    if (token) headers["Authorization"] = `Bearer ${token}`;

    const response = await fetch(`${API_URL}/download/${id}`, {
      method: "GET",
      headers,
    });

    if (!response.ok) throw new Error("Failed to download document");

    // Trigger the browser download via a temporary link element
    const blob = await response.blob();
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();

    a.remove();
    window.URL.revokeObjectURL(url);
  },

  delete: async (id: number, token?: string | null) => {
    const headers: Record<string, string> = {};
    if (token) headers["Authorization"] = `Bearer ${token}`;

    const response = await fetch(`${API_URL}/${id}`, {
      method: "DELETE",
      headers,
    });

    if (!response.ok) throw new Error("Failed to delete document");
  },

  getAllForVessel: async (
    imoNo: string,
    token: string,
    startDate?: string,
    endDate?: string,
    category?: string
  ) => {
    const queryParams = new URLSearchParams();
    if (startDate) queryParams.append("startDate", startDate);
    if (endDate) queryParams.append("endDate", endDate);
    if (category) queryParams.append("category", category);

    const queryString = queryParams.toString() ? `?${queryParams.toString()}` : "";

    const response = await fetch(`${API_URL}/get-by-vessel/${imoNo}${queryString}`, {
      method: 'GET',
      headers: {
        "Authorization": `Bearer ${token}`
      }
    });

    if (!response.ok) throw new Error("Failed to fetch vessel documents");
    return await response.json();
  }
};
