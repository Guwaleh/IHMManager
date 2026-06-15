import { FormControl, MenuItem, Select, IconButton, Typography } from "@mui/material";
import { Trash2 } from "lucide-react";

interface Company {
  id: number;
  name: string;
}

interface CompanySelectorProps {
  selectedCompanyId: number | null;
  availableCompanies: Company[];
  isAdmin: boolean;
  onChange: (id: number | null) => void;
  onCreateCompany: () => void;
  onDeleteCompany: (company: Company) => void;
}

export function CompanySelector({
  selectedCompanyId,
  availableCompanies,
  isAdmin,
  onChange,
  onCreateCompany,
  onDeleteCompany,
}: CompanySelectorProps) {
  return (
    <FormControl size="small" sx={{ minWidth: 120, display: "inline-flex" }}>
      <Select
        value={selectedCompanyId ?? ""}
        onChange={(e) => {
          const val = String(e.target.value);
          onChange(val === "" ? null : Number(val));
        }}
        displayEmpty
        variant="outlined"
        inputProps={{ 'aria-label': 'Select Company' }}
        // Custom renderValue so the delete icon doesn't render in the closed state
        renderValue={(selected) => {
          if (!selected) return "Select Company";
          const company = availableCompanies.find(c => c.id === selected);
          return company ? company.name : "";
        }}
        sx={{
          height: 32,
          color: "white",
          fontSize: "0.8rem",
          fontWeight: 500,
          borderRadius: "20px",
          bgcolor: "rgba(255,255,255,0.05)",
          ".MuiOutlinedInput-notchedOutline": { border: "none" },
        }}
      >
        <MenuItem
          value=""
          onClickCapture={(e) => { e.stopPropagation(); onCreateCompany(); }}
          sx={{ fontWeight: "bold", color: "primary.main", borderBottom: "1px solid #eee" }}
        >
          + Create Company
        </MenuItem>

        {availableCompanies.map((c) => (
          <MenuItem
            key={c.id}
            value={c.id}
            sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}
          >
            <Typography variant="body2">{c.name}</Typography>
            {isAdmin && (
              <IconButton
                size="small"
                color="error"
                // Stop propagation on mouse down AND click so the menu doesn't close
                onMouseDown={(e) => e.stopPropagation()}
                onClick={(e) => { e.stopPropagation(); onDeleteCompany(c); }}
                sx={{ ml: 2, p: 0.5 }}
              >
                <Trash2 size={16} />
              </IconButton>
            )}
          </MenuItem>
        ))}
      </Select>
    </FormControl>
  );
}