using Api.DTOs;
using Api.Models;

namespace Api.Mappers
{
    public static class ComponentMappers
    {
        public static ComponentDto ToDto(this Component c)
        {
            return new ComponentDto
            {
                Id = c.Id,
                VesselId = c.VesselId,
                SDoCSupplierName = c.SDoCSupplierName,
                SDoCSupplierId = c.SDoCSupplierId,
                ManufacturerName = c.ManufacturerName,
                ManufacturerId = c.ManufacturerId,
                VisualCheck = c.VisualCheck,
                EquipmentName = c.EquipmentName,
                InstallationDate = c.InstallationDate,
                HazmatDeclaredInMD = c.HazmatDeclaredInMD,
                ToBeListedIn = c.ToBeListedIn,
                LastUpdated = c.LastUpdated,
                IsDeleted = c.IsDeleted,

                Locations = c.ComponentLocations?.Select(l => new ComponentLocationDto
                {
                    Id = l.Id,
                    ComponentId = l.ComponentId,
                    LocationName = l.LocationName,
                    Quantity = l.Quantity,
                    Unit = l.Unit,
                    Remarks = l.Remarks,
                    LastUpdated = l.LastUpdated
                }).ToList() ?? new List<ComponentLocationDto>(),

                Materials = c.ComponentMaterials?.Select(m => new ComponentMaterialDto
                {
                    Id = m.Id,
                    MaterialName = m.MaterialName,
                    Mass = m.Mass,
                    Unit = m.Unit,
                    PartsWhereUsed = m.PartsWhereUsed,
                    Remarks = m.Remarks,
                    LastUpdated = m.LastUpdated
                }).ToList() ?? new List<ComponentMaterialDto>()
            };
        }

        public static Component ToEntity(this ComponentDto dto)
        {
            return new Component
            {
                VesselId = dto.VesselId,
                SDoCSupplierName = dto.SDoCSupplierName,
                SDoCSupplierId = dto.SDoCSupplierId,
                ManufacturerName = dto.ManufacturerName,
                ManufacturerId = dto.ManufacturerId,
                VisualCheck = dto.VisualCheck,
                EquipmentName = dto.EquipmentName,
                InstallationDate = dto.InstallationDate,
                HazmatDeclaredInMD = dto.HazmatDeclaredInMD,
                ToBeListedIn = dto.ToBeListedIn,
                LastUpdated = dto.LastUpdated,

                ComponentLocations = dto.Locations?.Select(l => new ComponentLocation
                {
                    LocationName = l.LocationName ?? "Unknown",
                    Quantity = l.Quantity,
                    Unit = l.Unit ?? HazardousUnit.Pcs,
                    Remarks = l.Remarks ?? "",
                    LastUpdated = DateTime.UtcNow
                }).ToList() ?? new List<ComponentLocation>(),

                ComponentMaterials = dto.Materials?.Select(m => new ComponentMaterial
                {
                    MaterialName = m.MaterialName,
                    Mass = m.Mass,
                    Unit = m.Unit ?? HazardousUnit.Kg,
                    PartsWhereUsed = m.PartsWhereUsed ?? "",
                    Remarks = m.Remarks ?? "",
                    LastUpdated = DateTime.UtcNow
                }).ToList() ?? new List<ComponentMaterial>()
            };
        }

        // Syncs an existing component (and its child locations/materials) with the
        // incoming DTO: children missing from the DTO are removed, children with a
        // known Id are updated, and children with Id == 0 are created.
        public static void UpdateFromDto(this Component entity, ComponentDto dto)
        {
            entity.VesselId = dto.VesselId;
            entity.SDoCSupplierName = dto.SDoCSupplierName;
            entity.SDoCSupplierId = dto.SDoCSupplierId;
            entity.ManufacturerName = dto.ManufacturerName;
            entity.ManufacturerId = dto.ManufacturerId;
            entity.VisualCheck = dto.VisualCheck;
            entity.EquipmentName = dto.EquipmentName;
            entity.InstallationDate = dto.InstallationDate;
            entity.HazmatDeclaredInMD = dto.HazmatDeclaredInMD;
            entity.ToBeListedIn = dto.ToBeListedIn;
            entity.LastUpdated = DateTime.UtcNow;

            //------- Locations ---------

            if (entity.ComponentLocations == null) entity.ComponentLocations = new List<ComponentLocation>();

            // Remove locations that are no longer in the incoming DTO
            var incomingLocationIds = dto.Locations?.Select(l => l.Id).ToList() ?? new List<int>();

            var locationsToRemove = entity.ComponentLocations.Where(loc => !incomingLocationIds.Contains(loc.Id)).ToList();
            foreach (var loc in locationsToRemove)
            {
                entity.ComponentLocations.Remove(loc);
            }

            if (dto.Locations != null)
            {
                foreach (var locDto in dto.Locations)
                {
                    var existingLoc = entity.ComponentLocations.FirstOrDefault(l => l.Id == locDto.Id && locDto.Id != 0);

                    if (existingLoc != null)
                    {
                        existingLoc.LocationName = locDto.LocationName ?? "Unknown";
                        existingLoc.Quantity = locDto.Quantity;
                        existingLoc.Unit = locDto.Unit ?? HazardousUnit.Pcs;
                        existingLoc.Remarks = locDto.Remarks ?? "";
                    }
                    else
                    {
                        entity.ComponentLocations.Add(new ComponentLocation
                        {
                            LocationName = locDto.LocationName ?? "Unknown",
                            Quantity = locDto.Quantity,
                            Unit = locDto.Unit ?? HazardousUnit.Pcs,
                            Remarks = locDto.Remarks ?? "",
                            LastUpdated = DateTime.UtcNow
                        });
                    }
                }
            }

            //------- Materials ---------

            if (entity.ComponentMaterials == null) entity.ComponentMaterials = new List<ComponentMaterial>();

            // Remove materials that are no longer in the incoming DTO
            var incomingMaterialIds = dto.Materials?.Select(m => m.Id).ToList() ?? new List<int>();

            var materialsToRemove = entity.ComponentMaterials.Where(mat => !incomingMaterialIds.Contains(mat.Id)).ToList();
            foreach (var mat in materialsToRemove)
            {
                entity.ComponentMaterials.Remove(mat);
            }

            if (dto.Materials != null)
            {
                foreach (var matDto in dto.Materials)
                {
                    var existingMat = entity.ComponentMaterials.FirstOrDefault(m => m.Id == matDto.Id && matDto.Id != 0);

                    if (existingMat != null)
                    {
                        existingMat.MaterialName = matDto.MaterialName;
                        existingMat.Mass = matDto.Mass;
                        existingMat.Unit = matDto.Unit ?? HazardousUnit.Kg;
                        existingMat.PartsWhereUsed = matDto.PartsWhereUsed ?? "";
                        existingMat.Remarks = matDto.Remarks ?? "";
                    }
                    else
                    {
                        entity.ComponentMaterials.Add(new ComponentMaterial
                        {
                            MaterialName = matDto.MaterialName,
                            Mass = matDto.Mass,
                            Unit = matDto.Unit ?? HazardousUnit.Kg,
                            PartsWhereUsed = matDto.PartsWhereUsed ?? "",
                            Remarks = matDto.Remarks ?? "",
                            LastUpdated = DateTime.UtcNow
                        });
                    }
                }
            }
        }
    }
}