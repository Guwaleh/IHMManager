import { useState, useEffect, useRef } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "react-oidc-context";
import { useCompany } from "../context/CompanyContext";
import { ComponentService } from "../services/ComponentService";

export interface ProductRow {
  id: number;
  type: string;
  name: string;
  updatedDate: string;
  quantity: number;
  location: string;
  hazmat: string;
  totalWeight: string;
  whereUsed: string;
  remarks: string;
  isDeleted: boolean;
}

export function useVesselProducts(imoNo: string | undefined) {
  const navigate = useNavigate();
  const auth = useAuth();
  const { selectedCompanyId } = useCompany();
  const fileInputRef = useRef<HTMLInputElement>(null);

  const [products, setProducts] = useState<ProductRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);
  const [selectedRowId, setSelectedRowId] = useState<number | null>(null);
  const [startDate, setStartDate] = useState("");
  const [endDate, setEndDate] = useState("");
  const [searchText, setSearchText] = useState("");
  const [locationFilter, setLocationFilter] = useState("");
  const [typeFilter, setTypeFilter] = useState("");
  const [hazmatFilter, setHazmatFilter] = useState("");

  useEffect(() => {
    // Wait until authentication has settled before fetching
    if (auth.isLoading || !auth.isAuthenticated || !auth.user?.access_token) {
        return;
    }
    if (imoNo) loadComponents(imoNo);
  }, [imoNo, auth.isLoading, auth.isAuthenticated, auth.user?.access_token]);

  const loadComponents = async (imo: string, start: string = "", end: string = "", loc: string = "", type: string = "", haz: string = "") => {
    try {
      setLoading(true);
      const token = auth.user?.access_token;
      const data = await ComponentService.getByImo(imo, token, start || undefined, end || undefined, loc || undefined, type || undefined, haz || undefined);
      const mappedRows: ProductRow[] = data.map((item: any) => {
        const loc = item.locations?.[0] ?? {};
        const mat = item.materials?.[0] ?? {};
        const total = mat.mass != null && loc.quantity != null
          ? `${+(mat.mass * loc.quantity).toFixed(4)} ${mat.unit ?? ""}`.trim()
          : "-";
        return {
          id: item.id,
          type: item.toBeListedIn || "-",
          name: item.equipmentName || "Unknown Item",
          // ISO format (yyyy-mm-dd) so the date column also sorts correctly as text
          updatedDate: item.lastUpdated
            ? new Date(item.lastUpdated).toISOString().slice(0, 10)
            : "-",
          quantity: loc.quantity ?? 0,
          location: loc.locationName ?? "-",
          hazmat: item.hazmatDeclaredInMD ? "Yes" : "No hazmat",
          totalWeight: total,
          whereUsed: mat.partsWhereUsed || "-",
          remarks: mat.remarks || "-",
          isDeleted: item.isDeleted ?? false,
        };
      });
      setProducts(mappedRows);
    } catch (err) {
      console.error("Failed to load components:", err);
    } finally {
      setLoading(false);
    }
  };

  const handleApplyFilter = () => {
    if (imoNo) loadComponents(imoNo, startDate, endDate, locationFilter, typeFilter, hazmatFilter);
  };

  const handleClearFilter = () => {
    setStartDate(""); setEndDate(""); setLocationFilter(""); setTypeFilter(""); setHazmatFilter("");
    if (imoNo) loadComponents(imoNo);
  };

  const handleExport = async () => {
    if (!imoNo) return;
    try {
      const blob = await ComponentService.exportExcel(imoNo, auth.user?.access_token);
      const url = window.URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.setAttribute("download", `IHM_Export_Vessel_${imoNo}.xlsx`);
      document.body.appendChild(link);
      link.click();
      link.parentNode?.removeChild(link);
      window.URL.revokeObjectURL(url);
    } catch (error) {
      console.error("Export error:", error);
      alert("Failed to export Excel file.");
    }
  };

  const handleExportPdf = async () => {
    if (!imoNo) return;
    try {
      const blob = await ComponentService.exportPdf(imoNo, auth.user?.access_token);
      const url = window.URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.setAttribute("download", `IHM_Export_Vessel_${imoNo}.pdf`);
      document.body.appendChild(link);
      link.click();
      link.parentNode?.removeChild(link);
      window.URL.revokeObjectURL(url);
    } catch (error) {
      console.error("PDF export error:", error);
      alert("Failed to export PDF file.");
    }
  };

  const handleImportClick = () => fileInputRef.current?.click();

  const handleFileChange = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file || !imoNo) return;
    try {
      setLoading(true);
      await ComponentService.importExcel(imoNo, file, auth.user?.access_token, selectedCompanyId);
      await loadComponents(imoNo, startDate, endDate);
      alert("Import Successful!");
    } catch (error: any) {
      console.error("Import error:", error);
      alert(error?.message ?? "Failed to import file. Please check the format.");
    } finally {
      setLoading(false);
      if (fileInputRef.current) fileInputRef.current.value = "";
    }
  };

  const handleMenuOpen = (event: React.MouseEvent<HTMLButtonElement>, id: number) => {
    setAnchorEl(event.currentTarget);
    setSelectedRowId(id);
  };

  const handleMenuClose = () => {
    setAnchorEl(null);
    setSelectedRowId(null);
  };

  const handleEdit = () => {
    if (selectedRowId) navigate(`/edit-component/${selectedRowId}`);
    handleMenuClose();
  };

  const handleSoftDelete = async () => {
    if (!selectedRowId) { handleMenuClose(); return; }
    try {
      await ComponentService.softDelete(selectedRowId, auth.user?.access_token, selectedCompanyId);
      setProducts(prev => prev.map(p => p.id === selectedRowId ? { ...p, isDeleted: true } : p));
    } catch (error) {
      console.error(error);
    }
    handleMenuClose();
  };

  const handleRestore = async () => {
    if (!selectedRowId) { handleMenuClose(); return; }
    try {
      await ComponentService.restore(selectedRowId, auth.user?.access_token, selectedCompanyId);
      setProducts(prev => prev.map(p => p.id === selectedRowId ? { ...p, isDeleted: false } : p));
    } catch (error) {
      console.error(error);
    }
    handleMenuClose();
  };

  const handleDelete = async () => {
    if (selectedRowId && window.confirm("Are you sure you want to delete this component?")) {
      try {
        await ComponentService.deleteById(selectedRowId, auth.user?.access_token, selectedCompanyId);
        if (imoNo) loadComponents(imoNo, startDate, endDate);
      } catch (error) {
        console.error(error);
      }
    }
    handleMenuClose();
  };

  const filteredProducts = searchText
    ? products.filter((p) => p.name?.toLowerCase().includes(searchText.toLowerCase()))
    : products;

  return {
    products: filteredProducts,
    loading,
    fileInputRef,
    anchorEl,
    startDate,
    endDate,
    setStartDate,
    setEndDate,
    locationFilter,
    setLocationFilter,
    typeFilter,
    setTypeFilter,
    hazmatFilter,
    setHazmatFilter,
    searchText,
    setSearchText,
    handleApplyFilter,
    handleClearFilter,
    handleExport,
    handleExportPdf,
    handleImportClick,
    handleFileChange,
    handleMenuOpen,
    handleMenuClose,
    selectedRowId,
    handleEdit,
    handleSoftDelete,
    handleRestore,
    handleDelete,
  };
}
