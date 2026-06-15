import { useState, useEffect, useMemo } from "react";
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Typography,
  Autocomplete,
  TextField,
  Box,
  CircularProgress,
  Alert,
  IconButton
} from "@mui/material";
import { Search, X } from "lucide-react";
import debounce from "lodash/debounce";
import { VesselService, type VesselSearchResult } from "../../services/VesselService";

import { useAuth } from "react-oidc-context";

interface AddVesselDialogProps {
  open: boolean;
  onClose: () => void;
  onVesselAdded: () => void;
  companyId: string;
}

export default function AddVesselDialog({ open, onClose, onVesselAdded, companyId }: AddVesselDialogProps) {
  const auth = useAuth();
  const [value, setValue] = useState<VesselSearchResult | null>(null);
  const [inputValue, setInputValue] = useState("");
  const [options, setOptions] = useState<VesselSearchResult[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const fetchVessels = useMemo(
    () =>
      debounce(async (request: { input: string }, callback: (results?: VesselSearchResult[]) => void) => {
        try {
          if (!auth.user?.access_token) return;
          const results = await VesselService.searchGlobal(request.input, auth.user.access_token);
          callback(results);
        } catch (err) {
            console.error(err);
            callback([]);
        }
      }, 500),
    [auth.user?.access_token],
  );

  useEffect(() => {
    let active = true;

    if (inputValue === "") {
      setOptions(value ? [value] : []);
      return undefined;
    }

    setLoading(true);

    fetchVessels({ input: inputValue }, (results?: VesselSearchResult[]) => {
      if (active) {
        let newOptions: VesselSearchResult[] = [];
        if (value) {
          newOptions = [value];
        }
        if (results) {
          newOptions = [...newOptions, ...results];
        }
        const uniqueOptions = Array.from(new Set(newOptions.map(a => a.imoNo)))
            .map(imo => newOptions.find(a => a.imoNo === imo)!);

        setOptions(uniqueOptions);
        setLoading(false);
      }
    });

    return () => {
      active = false;
    };
  }, [value, inputValue, fetchVessels]);

  const handleAdd = async () => {
    if (!value || !auth.user?.access_token) return;
    try {
        setLoading(true);
        setError(null);

        const vesselPayload = {
            ...value,
            companyId: Number(companyId) // API expects a numeric companyId
        };

        await VesselService.addVessel(vesselPayload, auth.user.access_token);

        onVesselAdded();
        handleClose();
    } catch (err: any) {
        setError("Could not add vessel. It might already exist in your fleet or you lack permission.");
        setLoading(false);
    }
  };

  const handleClose = () => {
      setValue(null);
      setInputValue("");
      setOptions([]);
      setError(null);
      onClose();
  }

  return (
    <Dialog open={open} onClose={handleClose} fullWidth maxWidth="sm">
      <DialogTitle sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', pb: 1 }}>
        <Typography variant="h6" component="span" sx={{ fontWeight: 600 }}>Add new vessel for IHM</Typography>
        <IconButton onClick={handleClose} size="small"><X size={20} /></IconButton>
      </DialogTitle>
      
      <DialogContent sx={{ pt: 2 }}>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 3 }}>
          To add IHM to a new vessel, please search for your vessel in the field below
          and click "add vessel".
        </Typography>

        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

        <Typography variant="subtitle2" sx={{ fontWeight: 600, mb: 1 }}>
          Select vessel
        </Typography>

        <Autocomplete
          getOptionLabel={(option) => typeof option === 'string' ? option : `${option.name} (IMO: ${option.imoNo})`}
          filterOptions={(x) => x}
          options={options}
          autoComplete
          includeInputInList
          filterSelectedOptions
          isOptionEqualToValue={(option, value) => option.imoNo === value.imoNo}
          value={value}
          onChange={(_event: any, newValue: VesselSearchResult | null) => {
            setValue(newValue);
          }}
          inputValue={inputValue}
          onInputChange={(_event, newInputValue) => {
            setInputValue(newInputValue);
          }}
          loading={loading}
          noOptionsText="No vessels found"
          renderInput={(params) => (
            <TextField
              {...params}
              placeholder="Search by Vessel Name or IMO..."
              fullWidth
              size="small"
              InputProps={{
                ...params.InputProps,
                startAdornment: (
                    <>
                    <Box sx={{ color: 'text.secondary', mr: 1, display: 'flex' }}><Search size={18} /></Box>
                    {params.InputProps.startAdornment}
                    </>
                ),
                endAdornment: (
                  <>
                    {loading ? <CircularProgress color="inherit" size={20} /> : null}
                    {params.InputProps.endAdornment}
                  </>
                ),
              }}
            />
          )}
          renderOption={(props, option) => {
            const { key, ...otherProps } = props;
            return (
              <li key={key} {...otherProps}>
                <Box>
                  <Typography variant="body1" sx={{ fontWeight: 600 }}>
                    {option.name}
                  </Typography>
                  <Typography variant="body2" color="text.secondary">
                    IMO: {option.imoNo}
                  </Typography>
                </Box>
              </li>
            );
          }}
        />
      </DialogContent>
      
      <DialogActions sx={{ p: 3, pt: 0 }}>
        <Button onClick={handleClose} variant="text" sx={{ color: '#0066cc', fontWeight: 600, textTransform: 'none' }}>
          Cancel
        </Button>
        <Button 
            onClick={handleAdd} 
            variant="contained" 
            disabled={!value || loading}
            sx={{ bgcolor: '#0f172a', textTransform: 'none', fontWeight: 600, px: 3 }}
        >
          {loading ? "Adding..." : "Add vessel"}
        </Button>
      </DialogActions>
    </Dialog>
  );
}