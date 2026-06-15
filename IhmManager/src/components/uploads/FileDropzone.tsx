import { useCallback } from "react";
import { useDropzone } from "react-dropzone";
import { Typography, IconButton } from "@mui/material";
import { Trash2 } from "lucide-react";
import type { ExistingFile } from "../../models/Component";

interface FileDropzoneProps {
  label: string;
  files: ExistingFile[];
  setFiles: React.Dispatch<React.SetStateAction<ExistingFile[]>>;
  onViewFile?: (id: number) => void;
}

export function FileDropzone({ label, files, setFiles, onViewFile }: FileDropzoneProps) {
  const onDrop = useCallback((acceptedFiles: File[]) => {
    const mapped = acceptedFiles.map(file => ({ name: file.name, file }));
    setFiles(prev => [...prev, ...mapped]);
  }, [setFiles]);

  const removeFile = (index: number) => {
    setFiles(prev => prev.filter((_, i) => i !== index));
  };

  const handleFileClick = (e: React.MouseEvent, file: ExistingFile) => {
    e.stopPropagation(); // Prevent the dropzone from opening the file dialog

    if (file.id) {
      // Existing file from the server
      onViewFile?.(file.id);
    } else if (file.file) {
      // Pending local file — preview it in a new tab
      const fileUrl = URL.createObjectURL(file.file);
      window.open(fileUrl, "_blank");
    }
  };

  const { getRootProps, getInputProps, isDragActive } = useDropzone({ onDrop, multiple: true });

  return (
    <div {...getRootProps()} style={{ border: "2px dashed gray", padding: 20, marginBottom: 20, cursor: "pointer" }}>
      <input {...getInputProps()} />
      <Typography variant="body2" sx={{ color: "text.secondary" }}>
        {isDragActive ? "Drop here..." : `Drag & drop or click to select (${label})`}
      </Typography>
      {files.length > 0 && (
        <ul style={{ marginTop: 10, listStyle: "none", padding: 0 }}>
          {files.map((file, idx) => (
            <li key={file.id ?? idx} style={{ display: "flex", alignItems: "center", justifyContent: "space-between", marginBottom: 4 }}>
              <span
                onClick={(e) => handleFileClick(e, file)}
                style={{ fontSize: "0.75rem", color: "#0a2540", textDecoration: "underline", cursor: "pointer" }}
              >
                {file.name} {!file.id && " (pending upload)"}
              </span>
              <IconButton size="small" onClick={(e) => { e.stopPropagation(); removeFile(idx); }}>
                <Trash2 size={14} color="red" />
              </IconButton>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}