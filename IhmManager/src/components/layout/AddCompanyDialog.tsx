import { useState } from "react";
import { Dialog, DialogTitle, DialogContent, DialogActions, TextField, Button } from "@mui/material";
import { useCompany } from "../../context/CompanyContext";

interface AddCompanyDialogProps {
  open: boolean;
  onClose: () => void;
}

export default function AddCompanyDialog({ open, onClose }: AddCompanyDialogProps) {
  const { addCompany } = useCompany();
  const [name, setName] = useState("");

  const handleSubmit = () => {
    if (name) {
      addCompany(name);
      setName("");
      onClose();
    }
  };

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Create New Company</DialogTitle>
      <DialogContent>
        <TextField
          autoFocus
          margin="dense"
          label="Company Name"
          fullWidth
          variant="outlined"
          value={name}
          onChange={(e) => setName(e.target.value)}
        />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button onClick={handleSubmit} variant="contained">Create</Button>
      </DialogActions>
    </Dialog>
  );
}
