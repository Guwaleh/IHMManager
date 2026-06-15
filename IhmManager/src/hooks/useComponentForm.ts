import { useEffect, useRef, useState } from "react";
import { useNavigate, useParams, useLocation } from "react-router-dom";
import { useAuth } from "react-oidc-context";
import { useCompany } from "../context/CompanyContext";
import { VesselService } from "../services/VesselService";
import { ComponentService } from "../services/ComponentService";
import { DocumentService } from "../services/DocumentService";
import LocationService from "../services/LocationService";
import type { Vessel } from "../models/Vessel";
import type { MaterialRow, LocationRow, ExistingFile } from "../models/Component";
import { useTableRows } from "./useTableRows";
import { LOCATION_OPTIONS } from "../data/locationOptions";

export function useComponentForm() {
  const navigate = useNavigate();
  const { id: routeId, imoNo } = useParams();
  const location = useLocation();
  const isEditMode = Boolean(routeId);

  const auth = useAuth();
  const { selectedCompanyId } = useCompany();

  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [loading, setLoading] = useState(false);
  const [vesselSavedLocations, setVesselSavedLocations] = useState<string[]>([]);

  // Merged list: 10 predefined defaults + any custom locations saved for this vessel
  const allLocationOptions = [...new Set([...LOCATION_OPTIONS, ...vesselSavedLocations])];

  // Form fields
  const [vesselId, setVesselId] = useState<number | string>("");
  const [sdocCompany, setSdocCompany] = useState("");
  const [visualCheck, setVisualCheck] = useState("no");
  const [manufacturer, setManufacturer] = useState("");
  const [equipmentName, setEquipmentName] = useState("");
  const [installType, setInstallType] = useState("date");
  const [installDate, setInstallDate] = useState("");
  const [hazmatDeclared, setHazmatDeclared] = useState("no");
  const [listedIn, setListedIn] = useState("IHM Part I.2 Machinery & Equipment");

  // File states
  const [sdocFiles, setSdocFiles] = useState<ExistingFile[]>([]);
  const [mdFiles, setMdFiles] = useState<ExistingFile[]>([]);
  const [otherFiles, setOtherFiles] = useState<ExistingFile[]>([]);
  const originalFileIds = useRef<number[]>([]);

  // Table rows — destructure setRows so they're stable in useEffect deps
  const {
    rows: materialRows,
    setRows: setMaterialRows,
    addRow: addMaterialRow,
    removeRow: removeMaterialRow,
    updateRow: updateMaterial,
  } = useTableRows<MaterialRow>([
    { id: 1, materialName: null, mass: 0, unit: "Kg", partsWhereUsed: "", remarks: "" },
  ]);

  const {
    rows: locationRows,
    setRows: setLocationRows,
    addRow: addLocationRow,
    removeRow: removeLocationRow,
    updateRow: updateLocation,
  } = useTableRows<LocationRow>([
    { id: 1, locationName: "", quantity: 1, unit: "Pcs", remarks: "" },
  ]);

  // Load vessels
  useEffect(() => {
    if (auth.user?.access_token && selectedCompanyId) {
      VesselService.getAll(auth.user.access_token, selectedCompanyId)
        .then(setVessels)
        .catch(console.error);
    }
  }, [auth.user?.access_token, selectedCompanyId]);

  // When vessel changes, fetch that vessel's saved custom locations
  useEffect(() => {
    if (!vesselId) return;
    LocationService.getByVessel(vesselId, auth.user?.access_token)
      .then(setVesselSavedLocations)
      .catch(() => {});
  }, [vesselId, auth.user?.access_token]);

  // Save a new custom location to the vessel and add it to local list immediately
  const handleSaveLocation = async (name: string) => {
    if (!vesselId || !name.trim()) return;
    await LocationService.save(vesselId, name.trim(), auth.user?.access_token);
    setVesselSavedLocations(prev => [...new Set([...prev, name.trim()])]);
  };

  // Delete a custom location from the vessel and remove it from local list
  const handleDeleteLocation = async (name: string) => {
    if (!vesselId || !name.trim()) return;
    await LocationService.delete(vesselId, name.trim(), auth.user?.access_token);
    setVesselSavedLocations(prev => prev.filter(l => l !== name));
  };

  // Pre-select vessel from URL or navigation state
  useEffect(() => {
    const targetImo = imoNo || location.state?.imoNo;
    if (!isEditMode && targetImo && vessels.length > 0 && !vesselId) {
      const found = vessels.find(v => v.imoNo == targetImo);
      if (found) setVesselId(found.id);
    }
  }, [vessels, location.state, imoNo, isEditMode, vesselId]);

  // Load data in edit mode
  useEffect(() => {
    if (isEditMode && routeId) {
      setLoading(true);
      ComponentService.getById(routeId, auth.user?.access_token)
        .then(async (data) => {
          setVesselId(data.vesselId || data.VesselId || "");
          setSdocCompany(data.sDoCSupplierName || data.SDoCSupplierName || "");
          setManufacturer(data.manufacturerName || data.ManufacturerName || "");
          setEquipmentName(data.equipmentName || data.EquipmentName || "");
          setVisualCheck((data.visualCheck || data.VisualCheck) ? "yes" : "no");
          setHazmatDeclared((data.hazmatDeclaredInMD || data.HazmatDeclaredInMD) ? "yes" : "no");
          setListedIn(data.toBeListedIn || data.ToBeListedIn || "IHM Part I.2 Machinery & Equipment");

          const iDate = data.installationDate || data.InstallationDate;
          if (iDate) {
            setInstallType("date");
            setInstallDate(iDate.split("T")[0]);
          } else {
            setInstallType("not_yet");
          }

          const apiMaterials = data.materials || data.Materials || [];
          setMaterialRows(apiMaterials.map((m: any) => ({
            id: m.id || m.Id || 0,
            materialName: m.materialName || m.MaterialName || null,
            mass: m.mass || m.Mass || 0,
            unit: m.unit || m.Unit || "kg",
            partsWhereUsed: m.partsWhereUsed || m.PartsWhereUsed || "",
            remarks: m.remarks || m.Remarks || "",
          })));

          const apiLocations = data.locations || data.Locations || [];
          setLocationRows(apiLocations.map((l: any) => ({
            id: l.id || l.Id || 0,
            locationName: l.locationName || l.LocationName || "",
            quantity: l.quantity || l.Quantity || 1,
            unit: l.unit || l.Unit || "pcs",
            remarks: l.remarks || l.Remarks || "",
          })));

          const documents = await DocumentService.getByComponent(routeId, auth.user?.access_token);
          originalFileIds.current = documents.map((d: any) => d.id);
          setSdocFiles(documents.filter((d: any) => d.category === "sdoc").map((d: any) => ({ id: d.id, name: d.originalFileName })));
          setMdFiles(documents.filter((d: any) => d.category === "md").map((d: any) => ({ id: d.id, name: d.originalFileName })));
          setOtherFiles(documents.filter((d: any) => d.category === "other").map((d: any) => ({ id: d.id, name: d.originalFileName })));
        })
        .catch((err) => console.error("Failed to load component", err))
        .finally(() => setLoading(false));
    }
  }, [isEditMode, routeId]);

  const handleViewDocument = async (id: number) => {
    try {
      const url = await DocumentService.getViewUrl(id, auth.user?.access_token);
      window.open(url, "_blank", "noopener,noreferrer");
    } catch (err) {
      console.error("Failed to open document", err);
      alert("Could not open document. Please try again.");
    }
  };

  const handleHazmatChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const value = e.target.value;
    setHazmatDeclared(value);
    if (value === "no") {
      setListedIn("");
    } else if (!listedIn) {
      setListedIn("IHM Part I.2 Machinery & Equipment");
    }
  };

  const handleSubmit = async () => {
    if (!vesselId) return alert("Please select a vessel");
    setLoading(true);

    const payload = {
      vesselId: Number(vesselId),
      sDoCSupplierName: sdocCompany,
      manufacturerName: manufacturer,
      visualCheck: visualCheck === "yes",
      equipmentName,
      installationDate: installType === "date" && installDate ? new Date(installDate).toISOString() : null,
      hazmatDeclaredInMD: hazmatDeclared === "yes",
      toBeListedIn: hazmatDeclared === "yes" ? listedIn : null,
      lastUpdated: new Date().toISOString(),
      // Rows added in the UI get Date.now() as a temporary id (> 2e9);
      // the API treats id 0 as "create new"
      locations: locationRows.map(l => ({
        id: (l.id && l.id < 2_000_000_000) ? l.id : 0,
        locationName: l.locationName,
        quantity: Number(l.quantity),
        unit: l.unit,
        remarks: l.remarks,
        lastUpdated: new Date().toISOString(),
      })),
      materials: materialRows.map(m => ({
        id: (m.id && m.id < 2_000_000_000) ? m.id : 0,
        materialName: m.materialName,
        mass: Number(m.mass),
        unit: m.unit,
        partsWhereUsed: m.partsWhereUsed,
        remarks: m.remarks,
        lastUpdated: new Date().toISOString(),
      })),
    };

    try {
      const token = auth.user?.access_token;
      let componentId: number;
      if (isEditMode && routeId) {
        await ComponentService.update(routeId, payload, token, selectedCompanyId);
        componentId = Number(routeId);
      } else {
        const response = await ComponentService.create(payload, token, selectedCompanyId);
        componentId = response.componentId;
      }

      const currentIds = [...sdocFiles, ...mdFiles, ...otherFiles].map(f => f.id).filter(Boolean) as number[];
      const deletedIds = isEditMode ? originalFileIds.current.filter(oid => !currentIds.includes(oid)) : [];
      await DocumentService.sync(componentId, { sdoc: sdocFiles, md: mdFiles, other: otherFiles }, deletedIds, token);

      navigate(-1);
    } catch (err) {
      console.error(err);
      alert(`Error ${isEditMode ? "updating" : "creating"} component`);
    } finally {
      setLoading(false);
    }
  };

  return {
    isEditMode,
    loading,
    navigate,
    vessels,
    vesselId, setVesselId,
    sdocCompany, setSdocCompany,
    visualCheck, setVisualCheck,
    manufacturer, setManufacturer,
    equipmentName, setEquipmentName,
    installType, setInstallType,
    installDate, setInstallDate,
    hazmatDeclared, handleHazmatChange,
    listedIn, setListedIn,
    materials: { rows: materialRows, addRow: addMaterialRow, removeRow: removeMaterialRow, updateRow: updateMaterial },
    locations: { rows: locationRows, addRow: addLocationRow, removeRow: removeLocationRow, updateRow: updateLocation },
    allLocationOptions,
    handleSaveLocation,
    handleDeleteLocation,
    sdocFiles, setSdocFiles,
    mdFiles, setMdFiles,
    otherFiles, setOtherFiles,
    handleSubmit,
    handleViewDocument,
  };
}
