export interface IhmProduct {
  id: number;
  type: string;       // e.g., "IHM Part I-2 Machinery..."
  quantity: number;   // e.g., 1
  name: string;       // e.g., "Fire Detection System"
  location: string;   // e.g., "Bridge deck"
  hazmat: string;     // e.g., "Lead and lead compounds"
  totalWeight: string; // e.g., "65 g"
  whereUsed: string;  // e.g., "Part of battery electrodes"
  updatedDate: string;
}