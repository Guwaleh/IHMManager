export type HazardousUnit =
  | "MgPerKg"
  | "Mg"
  | "G"
  | "Kg"
  | "Tonnes"
  | "Percent"
  | "Liter"
  | "Ml"
  | "M2"
  | "M3"
  | "Pcs";

export type HazardousMaterial =
  // Annex I (EU SRR / HKC Appendix 1)
  | "Asbestos"
  | "ODS"
  | "PCB"
  | "AntiCorrosionOrganotin"
  | "AntiCorrosionCybutryne"
  | "PFOS"
  // Annex II (EU SRR / HKC Appendix 2)
  | "CadmiumCompounds"
  | "HexavalentChromium"
  | "LeadCompounds"
  | "MercuryCompounds"
  | "PBB"
  | "PBDE"
  | "PolychlorinatedNaphthalenes"
  | "RadioactiveSubstances"
  | "ShortChainChlorinatedParaffins"
  | "HBCDD";

export interface MaterialRow {
  id: number;
  materialName: HazardousMaterial | null;
  mass: number;
  unit: HazardousUnit | null;
  partsWhereUsed: string;
  remarks: string;
}

export interface LocationRow {
  id: number;
  locationName: string;
  quantity: number;
  unit: HazardousUnit | null;
  remarks: string;
}

export type ExistingFile = {
  id?: number;
  name: string;
  file?: File;
};
