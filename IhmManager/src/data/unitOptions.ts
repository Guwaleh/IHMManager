import type { HazardousUnit } from "../models/Component";

export interface UnitOption {
  value: HazardousUnit;
  label: string;
}

// Fixed unit list matching the HazardousUnit enum in the backend.
// Stored as enum name (e.g. "MgPerKg"), displayed as human label (e.g. "mg/kg").
export const UNIT_OPTIONS: UnitOption[] = [
  { value: "MgPerKg",  label: "mg/kg"  },
  { value: "Mg",       label: "mg"     },
  { value: "G",        label: "g"      },
  { value: "Kg",       label: "kg"     },
  { value: "Tonnes",   label: "tonnes" },
  { value: "Percent",  label: "%"      },
  { value: "Liter",    label: "liter"  },
  { value: "Ml",       label: "ml"     },
  { value: "M2",       label: "m²"     },
  { value: "M3",       label: "m³"     },
  { value: "Pcs",      label: "pcs"    },
];

/** Returns the display label for a HazardousUnit enum value */
export function getUnitLabel(unit: HazardousUnit | null | undefined): string {
  return UNIT_OPTIONS.find((o) => o.value === unit)?.label ?? unit ?? "";
}
