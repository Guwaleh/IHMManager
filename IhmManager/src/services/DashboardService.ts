export interface MaterialFrequency {
  materialName: string;
  count: number;
}

export interface DashboardData {
  totalVessels: number;
  totalComponents: number;
  totalHazmatDeclarations: number;
  vesselsWithIhm: number;
  vesselsWithoutIhm: number;
  componentsMissingSdoc: number;
  componentsMissingMd: number;
  componentsWithThresholdViolations: number;
  topMaterials: MaterialFrequency[];
}

const DashboardService = {
  async get(companyId: number, token: string): Promise<DashboardData> {
    const res = await fetch(`/api/Company/${companyId}/dashboard`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error("Failed to fetch dashboard data");
    return res.json();
  },
};

export default DashboardService;
