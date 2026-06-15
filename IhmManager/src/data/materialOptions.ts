import type { HazardousUnit } from "../models/Component";

export interface MaterialOption {
  value: string;
  label: string;
  annex: string;
  threshold: number | null;         // null = no threshold (always flag regardless of quantity)
  thresholdUnit: HazardousUnit | null;
  thresholdLabel: string;           // display string shown in UI e.g. "50 mg/kg" or "No threshold value"
}

export const MATERIAL_OPTIONS: MaterialOption[] = [
  // ── Annex I (EU SRR / HKC Appendix 1) ─────────────────────────────────────
  {
    value: "Asbestos",
    label: "Asbestos",
    annex: "Annex I",
    threshold: 0.1,
    thresholdUnit: "Percent",
    thresholdLabel: "0.10%",
  },
  {
    value: "ODS",
    label: "ODS - Ozone-depleting substances",
    annex: "Annex I",
    threshold: null,
    thresholdUnit: null,
    thresholdLabel: "No threshold value",
  },
  {
    value: "PCB",
    label: "PCB - Polychlorinated biphenyls",
    annex: "Annex I",
    threshold: 50,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "50 mg/kg",
  },
  {
    value: "AntiCorrosionOrganotin",
    label: "Anti-fouling systems containing organotin",
    annex: "Annex I",
    threshold: 2500,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "2500 mg total tin/kg",
  },
  {
    value: "AntiCorrosionCybutryne",
    label: "Anti-fouling systems containing cybutryne",
    annex: "Annex I",
    threshold: 1000,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "1000 mg/kg",
  },
  {
    value: "PFOS",
    label: "PFOS - Perfluorooctane sulfonic acid",
    annex: "Annex I",
    threshold: 10,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "10 mg/kg",
  },

  // ── Annex II (EU SRR / HKC Appendix 2) ────────────────────────────────────
  {
    value: "CadmiumCompounds",
    label: "Cadmium and Cadmium Compounds",
    annex: "Annex II",
    threshold: 100,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "100 mg/kg",
  },
  {
    value: "HexavalentChromium",
    label: "Hexavalent Chromium and Hexavalent Chromium Compounds",
    annex: "Annex II",
    threshold: 1000,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "1000 mg/kg",
  },
  {
    value: "LeadCompounds",
    label: "Lead and Lead Compounds",
    annex: "Annex II",
    threshold: 1000,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "1000 mg/kg",
  },
  {
    value: "MercuryCompounds",
    label: "Mercury and Mercury Compounds",
    annex: "Annex II",
    threshold: 1000,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "1000 mg/kg",
  },
  {
    value: "PBB",
    label: "Polybrominated Biphenyl (PBBs)",
    annex: "Annex II",
    threshold: 50,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "50 mg/kg",
  },
  {
    value: "PBDE",
    label: "Polybrominated Diphenyl Ethers (PBDEs)",
    annex: "Annex II",
    threshold: 1000,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "1000 mg/kg",
  },
  {
    value: "PolychlorinatedNaphthalenes",
    label: "Polychlorinated Naphthalenes (more than 3 chlorine atoms)",
    annex: "Annex II",
    threshold: 50,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "50 mg/kg",
  },
  {
    value: "RadioactiveSubstances",
    label: "Radioactive Substances",
    annex: "Annex II",
    threshold: null,
    thresholdUnit: null,
    thresholdLabel: "No threshold value",
  },
  {
    value: "ShortChainChlorinatedParaffins",
    label: "Certain Short chain Chlorinated Paraffin (Alkanes, C10-C13)",
    annex: "Annex II",
    threshold: 1,
    thresholdUnit: "Percent",
    thresholdLabel: "1%",
  },
  {
    value: "HBCDD",
    label: "Brominated Flame Retardant (HBCDD)",
    annex: "Annex II",
    threshold: 100,
    thresholdUnit: "MgPerKg",
    thresholdLabel: "100 mg/kg",
  },
];
