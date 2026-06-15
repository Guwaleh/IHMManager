// Mirrors VesselDto returned by the API
export interface Vessel {
  id: number;
  name: string;
  imoNo: string;
  addedDate: string;
  lastUpdated: string;
  companyId: number;
}