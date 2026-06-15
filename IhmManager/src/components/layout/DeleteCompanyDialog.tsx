import { useState } from "react";
import { Dialog, DialogTitle, DialogContent, DialogActions, TextField, Button, Typography } from "@mui/material";
import { useCompany } from "../../context/CompanyContext";

interface DeleteCompanyDialogProps {
  open: boolean;
  company: { id: number; name: string } | null;
  onClose: () => void;
}

export default function DeleteCompanyDialog({ open, company, onClose }: DeleteCompanyDialogProps) {
  const { deleteCompany } = useCompany();
  const [confirmName, setConfirmName] = useState("");
  const [isDeleting, setIsDeleting] = useState(false);

  const handleDelete = async () => {
    if (company && confirmName === company.name) {
      setIsDeleting(true);
      try {
        await deleteCompany(company.id);
        setConfirmName("");
        onClose();
      } catch (error) {
        alert("Failed to delete company. Check console for details.");
      } finally {
        setIsDeleting(false);
      }
    }
  };

  const handleClose = () => {
    setConfirmName("");
    onClose();
  };

  if (!company) return null;

  return (
    <Dialog open={open} onClose={handleClose} maxWidth="sm" fullWidth>
      <DialogTitle sx={{ color: 'error.main', fontWeight: 'bold' }}>Delete Company</DialogTitle>
      <DialogContent>
        <Typography variant="body1" sx={{ mb: 2 }}>
          This action cannot be undone. To confirm, please type the exact name of the company: <strong>{company.name}</strong>
        </Typography>
        <TextField
          autoFocus
          margin="dense"
          label="Company Name"
          fullWidth
          variant="outlined"
          value={confirmName}
          onChange={(e) => setConfirmName(e.target.value)}
          autoComplete="off"
        />
      </DialogContent>
      <DialogActions sx={{ p: 2 }}>
        <Button onClick={handleClose} variant="outlined">Cancel</Button>
        <Button 
          onClick={handleDelete} 
          variant="contained" 
          color="error" 
          disableElevation
          disabled={confirmName !== company.name || isDeleting}
        >
          {isDeleting ? "Deleting..." : "Delete"}
        </Button>
      </DialogActions>
    </Dialog>
  );
}