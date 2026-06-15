import { useState } from "react";

export function useTableRows<T extends { id: number }>(initial: T[]) {
  const [rows, setRows] = useState<T[]>(initial);

  const addRow = (newRow: T) =>
    setRows(prev => [...prev, newRow]);

  const removeRow = (id: number) =>
    setRows(prev => prev.filter(r => r.id !== id));

  const updateRow = (id: number, field: keyof T, value: T[keyof T]) =>
    setRows(prev => prev.map(r => r.id === id ? { ...r, [field]: value } : r));

  return { rows, setRows, addRow, removeRow, updateRow };
}
